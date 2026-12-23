import type { AgentEvent, AgentMessageUpdated, AgentMode, AgentRunPurpose, AgentSession, ChangeAgentModelRequest, StartAgentRequest } from "../api/types/agents";
import type { DeleteLaneRequest, LaneDeletionPreview, LaneDeletionResult } from "../api/types/laneDeletions";
import type { CreateLaneRequest, Lane, RadarSnapshot } from "../api/types/radar";
import type { Repository, RepositoryBranches } from "../api/types/repositories";
import type { ImportSessionsResponse, SessionImportKey } from "../api/types/sessionImports";
import type { Settings, UpdateSettingsRequest } from "../api/types/settings";
import { ApiError } from "../api/apiError";
import { reloadAgentCatalog } from "../domain/agentCatalog/agentCatalogStore";
import { draftIds, laneDraftKey, removeDraft, sessionDraftKey } from "../domain/drafts/drafts";
import { keepUntilListed, withCreatedLanes } from "./createdLanes";
import { mergeEvents } from "./mergeEvents";
import { discardQueuedAgentEvents, flushAgentEvents } from "./eventBatcher";
import { initialLoads, runAgentForgotten } from "./serverEvents";
import {
  agentEventsStore,
  agentHistoryStore,
  agentsLoadedStore,
  agentsStore,
  radarStore,
  repositoriesStore,
  requireClient,
  settingsStore
} from "./stores";

export const EVENT_PAGE = 200;
const SESSION_PAGE = 100;
const RADAR_REQUESTS = 3;
const openLoads = new Map<string, Promise<void>>();
const olderLoads = new Map<string, Promise<void>>();
const deletedDuringRefresh = new Set<Set<string>>();
const radarUpdates = new Map<string, number>();

export async function loadInitialData(): Promise<void> {
  const results = await Promise.allSettled([
    refreshRepositories(),
    refreshAgents(),
    refreshSettings(),
    ...initialLoads()
  ]);
  const failure = results.find((result): result is PromiseRejectedResult => result.status === "rejected");
  if (failure) {
    throw failure.reason;
  }
}

export async function refreshRepositories(): Promise<void> {
  const repositories = await requireClient().getRepositories();
  const known = new Set(repositories.map((repository) => repository.id));
  repositoriesStore.set(repositories);
  radarStore.set((current) =>
    Object.keys(current).every((id) => known.has(id)) ? current : Object.fromEntries(Object.entries(current).filter(([id]) => known.has(id)))
  );
  await refreshRadars(repositories.map((repository) => repository.id));
}

async function refreshRadars(repositoryIds: string[]): Promise<void> {
  const waiting = [...repositoryIds];
  const refreshWaiting = async () => {
    for (let id = waiting.shift(); id !== undefined; id = waiting.shift()) {
      await refreshRadar(id).catch(() => undefined);
    }
  };
  await Promise.all(Array.from({ length: RADAR_REQUESTS }, refreshWaiting));
}

export async function refreshRadar(repositoryId: string): Promise<void> {
  const updatesAtStart = radarUpdates.get(repositoryId);
  const snapshot = await requireClient().getRadar(repositoryId);
  if (radarUpdates.get(repositoryId) === updatesAtStart) {
    storeRadar(snapshot);
  }
}

export function storeRadarUpdate(snapshot: RadarSnapshot): void {
  radarUpdates.set(snapshot.repositoryId, (radarUpdates.get(snapshot.repositoryId) ?? 0) + 1);
  storeRadar(snapshot);
}

function storeRadar(snapshot: RadarSnapshot): void {
  const shown = withCreatedLanes(snapshot);
  radarStore.set((current) => ({ ...current, [snapshot.repositoryId]: shown }));
}

export async function refreshAgents(): Promise<void> {
  const deleted = new Set<string>();
  deletedDuringRefresh.add(deleted);
  try {
    await loadAgents(deleted);
  } finally {
    deletedDuringRefresh.delete(deleted);
  }
}

async function loadAgents(deleted: ReadonlySet<string>): Promise<void> {
  const client = requireClient();
  const knownAtStart = new Set(Object.keys(agentsStore.get()));
  const draftedAtStart = draftIds("session");
  const snapshotIds = new Set<string>();
  let after: string | null = null;
  do {
    const page = await client.getAgents({ after, take: SESSION_PAGE, includeArchived: true });
    for (const session of page.sessions) {
      snapshotIds.add(session.id);
    }

    storeAgents(page.sessions.filter((session) => !deleted.has(session.id)));
    after = page.next;
  } while (after);

  agentsStore.set((current) => {
    const stale = Object.keys(current).filter((id) => knownAtStart.has(id) && !snapshotIds.has(id));
    if (stale.length === 0) {
      return current;
    }

    const next = { ...current };
    for (const id of stale) {
      delete next[id];
    }

    return next;
  });
  draftedAtStart.filter((id) => !(id in agentsStore.get())).forEach((id) => removeDraft(sessionDraftKey(id)));
  agentsLoadedStore.set(true);
}

function storeAgents(sessions: AgentSession[]): void {
  if (sessions.length === 0) {
    return;
  }

  agentsStore.set((current) => {
    const next = { ...current };
    for (const session of sessions) {
      const existing = next[session.id];
      if (!existing || existing.revision < session.revision) {
        next[session.id] = session;
      }
    }

    return next;
  });
}

export function storeAgent(session: AgentSession): void {
  agentsStore.set((current) => {
    const existing = current[session.id];
    if (existing && existing.revision >= session.revision) {
      return current;
    }

    return { ...current, [session.id]: session };
  });
}

export function storeQueuedMessage({ sessionId, message }: AgentMessageUpdated): void {
  agentsStore.set((current) => {
    const session = current[sessionId];
    if (!session) {
      return current;
    }

    const others = session.queuedMessages.filter((queued) => queued.id !== message.id);
    const queuedMessages = message.state === "Queued" ? [...others, message].sort((left, right) => left.createdAt.localeCompare(right.createdAt)) : others;
    if (queuedMessages.length === session.queuedMessages.length && queuedMessages.every((queued, index) => queued === session.queuedMessages[index])) {
      return current;
    }

    return { ...current, [sessionId]: { ...session, queuedMessages } };
  });
}

export async function refreshSettings(): Promise<void> {
  settingsStore.set(await requireClient().getSettings());
}

export async function saveSettings(settings: UpdateSettingsRequest): Promise<Settings> {
  const saved = await requireClient().updateSettings(settings);
  settingsStore.set(saved);
  return saved;
}

export async function registerRepository(path: string, baseBranch?: string): Promise<Repository> {
  const repository = await requireClient().registerRepository({ path, baseBranch: baseBranch || null });
  storeRepository(repository);
  await refreshRadar(repository.id);
  return repository;
}

export async function initializeRepository(path: string): Promise<Repository> {
  const repository = await requireClient().initializeRepository(path);
  storeRepository(repository);
  await refreshRadar(repository.id);
  return repository;
}

export function storeRepository(repository: Repository): void {
  repositoriesStore.set((current) =>
    [...current.filter((existing) => existing.id !== repository.id), repository].sort((left, right) =>
      left.name.localeCompare(right.name)
    )
  );
}

export async function addRepositoryFromServer(repository: Repository): Promise<void> {
  const known = repositoriesStore.get().some((existing) => existing.id === repository.id);
  storeRepository(repository);
  if (!known && !radarStore.get()[repository.id]) {
    await refreshRadar(repository.id);
  }
}

export async function importSessions(keys: SessionImportKey[]): Promise<ImportSessionsResponse> {
  const result = await requireClient().importSessions(keys);
  for (const session of result.imported) {
    storeAgent(session);
  }

  await Promise.all(
    [...new Set(result.imported.map((session) => session.repositoryId).filter((id): id is string => Boolean(id)))].map((id) =>
      refreshRadar(id).catch(() => undefined)
    )
  );
  return result;
}

export async function removeRepository(id: string): Promise<void> {
  await requireClient().removeRepository(id);
  forgetRepository(id);
}

export function forgetRepository(id: string): void {
  repositoriesStore.set((current) => current.filter((repository) => repository.id !== id));
  radarStore.get()[id]?.lanes.forEach((lane) => removeDraft(laneDraftKey(lane.id)));
  radarStore.set((current) => Object.fromEntries(Object.entries(current).filter(([key]) => key !== id)));
  for (const session of Object.values(agentsStore.get())) {
    if (session.repositoryId === id) {
      forgetAgent(session.id);
    }
  }
}

export async function createLane(repositoryId: string, request: CreateLaneRequest): Promise<Lane> {
  const lane = await requireClient().createLane(repositoryId, request);
  await refreshRadar(repositoryId);
  storeCreatedLane(repositoryId, lane);
  return lane;
}

function storeCreatedLane(repositoryId: string, lane: Lane): void {
  const snapshot = radarStore.get()[repositoryId];
  if (snapshot && !snapshot.lanes.some((known) => known.id === lane.id)) {
    keepUntilListed(lane);
    storeRadar(snapshot);
  }
}

function storeLaneName(repositoryId: string, laneId: string, name: string): void {
  radarStore.set((current) => {
    const snapshot = current[repositoryId];
    if (!snapshot?.lanes.some((lane) => lane.id === laneId && lane.name !== name)) {
      return current;
    }

    return {
      ...current,
      [repositoryId]: {
        ...snapshot,
        lanes: snapshot.lanes.map((lane) => (lane.id === laneId ? { ...lane, name } : lane)),
        overlaps: snapshot.overlaps.map((overlap) => ({
          ...overlap,
          lanes: overlap.lanes.map((entry) => (entry.laneId === laneId ? { ...entry, laneName: name } : entry))
        }))
      }
    };
  });
}

export async function renameLane(repositoryId: string, laneId: string, name: string): Promise<Lane> {
  const lane = await requireClient().renameLane(repositoryId, laneId, { name });
  storeLaneName(repositoryId, laneId, lane.name);
  return lane;
}

export async function setEmptyLaneArchived(repositoryId: string, laneId: string, archived: boolean): Promise<void> {
  if (archived) {
    await requireClient().archiveLane(repositoryId, laneId);
  } else {
    await requireClient().unarchiveLane(repositoryId, laneId);
  }
  await refreshRadar(repositoryId);
}

export function evictAgentEvents(id: string): void {
  discardQueuedAgentEvents(id);
  const without = <T>(current: Record<string, T>): Record<string, T> => {
    if (!(id in current)) {
      return current;
    }

    const next = { ...current };
    delete next[id];
    return next;
  };
  agentEventsStore.set(without);
  agentHistoryStore.set(without);
}

export function forgetAgent(id: string): void {
  discardQueuedAgentEvents(id);
  for (const deleted of deletedDuringRefresh) {
    deleted.add(id);
  }

  const without = <T>(current: Record<string, T>): Record<string, T> => {
    if (!(id in current)) {
      return current;
    }

    const next = { ...current };
    delete next[id];
    return next;
  };
  agentsStore.set(without);
  agentEventsStore.set(without);
  agentHistoryStore.set(without);
  removeDraft(sessionDraftKey(id));
  runAgentForgotten(id);
}

export async function loadLaneDeletion(repositoryId: string, laneId: string): Promise<LaneDeletionPreview> {
  return requireClient().getLaneDeletion(repositoryId, laneId);
}

export async function deleteLane(repositoryId: string, laneId: string, request: DeleteLaneRequest): Promise<LaneDeletionResult> {
  const result = await requireClient().deleteLane(repositoryId, laneId, request);
  if (request.removeWorktree) {
    removeDraft(laneDraftKey(laneId));
  }
  await Promise.all([refreshRadar(repositoryId).catch(() => undefined), refreshAgents()]);
  return result;
}

export async function cancelLaneDeletion(repositoryId: string, laneId: string): Promise<void> {
  await requireClient().cancelLaneDeletion(repositoryId, laneId);
  await refreshAgents();
}

export async function startAgent(request: StartAgentRequest): Promise<AgentSession> {
  try {
    const session = await requireClient().startAgent(request);
    storeAgent(session);
    return session;
  } catch (error) {
    if (error instanceof ApiError && error.errorCode === "Agent.Unavailable") {
      void reloadAgentCatalog();
    }
    throw error;
  }
}

export async function sendPrompt(id: string, prompt: string, attachmentIds: string[] = [], purpose?: AgentRunPurpose): Promise<void> {
  storeAgent(await requireClient().sendMessage(id, prompt, attachmentIds, purpose));
}

export async function cancelQueuedMessage(id: string, messageId: string): Promise<void> {
  storeAgent(await requireClient().cancelQueuedMessage(id, messageId));
}

export async function interruptAgent(id: string): Promise<void> {
  storeAgent(await requireClient().interruptAgent(id));
}

export async function clearAgent(id: string): Promise<void> {
  storeAgent(await requireClient().clearAgent(id));
}

export async function changeAgentMode(id: string, mode: AgentMode): Promise<void> {
  storeAgent(await requireClient().changeAgentMode(id, mode));
}

export async function changeAgentModel(id: string, request: ChangeAgentModelRequest): Promise<void> {
  storeAgent(await requireClient().changeAgentModel(id, request));
}

export async function stopAgent(id: string): Promise<void> {
  storeAgent(await requireClient().stopAgent(id));
}


export async function loadRepositoryBranches(repositoryId: string): Promise<RepositoryBranches> {
  return requireClient().getRepositoryBranches(repositoryId);
}

export async function archiveAgent(id: string): Promise<void> {
  storeAgent(await requireClient().archiveAgent(id));
}

export async function markAgentRead(id: string): Promise<void> {
  storeAgent(await requireClient().markAgentRead(id));
}

export async function unarchiveAgent(id: string): Promise<void> {
  storeAgent(await requireClient().unarchiveAgent(id));
}

export async function continueAgent(id: string, terminalClosed: boolean) {
  const session = await requireClient().continueAgent(id, { terminalClosed });
  storeAgent(session);
  return session;
}

function once(loads: Map<string, Promise<void>>, id: string, load: () => Promise<void>): Promise<void> {
  const running = loads.get(id);
  if (running) {
    return running;
  }

  const next = load().finally(() => loads.delete(id));
  loads.set(id, next);
  return next;
}

function setHistory(id: string, events: AgentEvent[], hasOlder: boolean): void {
  agentEventsStore.set((current) => ({ ...current, [id]: events }));
  agentHistoryStore.set((current) => ({ ...current, [id]: { hasOlder } }));
}

export function openAgentEvents(id: string, limit = EVENT_PAGE): Promise<void> {
  flushAgentEvents();
  return once(openLoads, id, async () => {
    const client = requireClient();
    const known = agentHistoryStore.get()[id];
    const cached = agentEventsStore.get()[id] ?? [];
    const last = cached.at(-1)?.sequence;
    if (known && last !== undefined) {
      const newer = await client.getAgentEvents(id, last, limit);
      if (newer.length < limit) {
        agentEventsStore.set((current) => ({ ...current, [id]: mergeEvents(current[id] ?? [], newer) }));
        return;
      }
    }

    agentEventsStore.set((current) => (current[id] ? current : { ...current, [id]: [] }));
    const tail = await client.getAgentEventTail(id, limit);
    flushAgentEvents();
    const live = (agentEventsStore.get()[id] ?? []).filter((event) => event.sequence > (tail.at(-1)?.sequence ?? 0));
    setHistory(id, mergeEvents(tail, live), tail.length === limit);
  });
}

export function loadOlderAgentEvents(id: string): Promise<void> {
  flushAgentEvents();
  return once(olderLoads, id, async () => {
    const first = agentEventsStore.get()[id]?.[0]?.sequence;
    if (first === undefined || !agentHistoryStore.get()[id]?.hasOlder) {
      return;
    }

    const page = await requireClient().getAgentEventsBefore(id, first, EVENT_PAGE);
    setHistory(id, mergeEvents(agentEventsStore.get()[id] ?? [], page), page.length === EVENT_PAGE);
  });
}
