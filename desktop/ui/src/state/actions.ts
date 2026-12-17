import type { AgentEvent, AgentMode, AgentSession, StartAgentRequest } from "../api/types/agents";
import type { DeleteLaneRequest, LaneDeletionPreview, LaneDeletionResult } from "../api/types/laneDeletions";
import type { CreateLaneRequest, Lane, RadarSnapshot } from "../api/types/radar";
import type { Repository, RepositoryBranches } from "../api/types/repositories";
import type { ImportSessionsResponse, SessionImportKey } from "../api/types/sessionImports";
import type { Settings, UpdateSettingsRequest } from "../api/types/settings";
import { loadAgentCatalog } from "../features/agentCatalog/agentCatalogStore";
import { forgetPendingInputs, refreshPendingInputs } from "./pendingInputs";
import { mergeEvents } from "./mergeEvents";
import {
  agentEventsStore,
  agentHistoryStore,
  agentsStore,
  radarStore,
  repositoriesStore,
  requireClient,
  settingsStore
} from "./stores";

export const EVENT_PAGE = 200;
export const SESSION_PAGE = 100;
const openLoads = new Map<string, Promise<void>>();
const olderLoads = new Map<string, Promise<void>>();
const deletedDuringRefresh = new Set<Set<string>>();
const radarUpdates = new Map<string, number>();

export async function loadInitialData(): Promise<void> {
  const results = await Promise.allSettled([
    refreshRepositories(),
    refreshAgents(),
    refreshSettings(),
    refreshPendingInputs(),
    loadAgentCatalog()
  ]);
  const failure = results.find((result): result is PromiseRejectedResult => result.status === "rejected");
  if (failure) {
    throw failure.reason;
  }
}

export async function refreshRepositories(): Promise<void> {
  const repositories = await requireClient().getRepositories();
  repositoriesStore.set(repositories);
  await Promise.all(repositories.map((repository) => refreshRadar(repository.id)));
}

export async function refreshRadar(repositoryId: string): Promise<void> {
  const updatesAtStart = radarUpdates.get(repositoryId);
  const snapshot = await requireClient().getRadar(repositoryId);
  if (radarUpdates.get(repositoryId) === updatesAtStart) {
    storeRadar(snapshot);
  }
}

export async function refreshRadars(): Promise<void> {
  await Promise.all(repositoriesStore.get().map((repository) => refreshRadar(repository.id)));
}

export function storeRadarUpdate(snapshot: RadarSnapshot): void {
  radarUpdates.set(snapshot.repositoryId, (radarUpdates.get(snapshot.repositoryId) ?? 0) + 1);
  storeRadar(snapshot);
}

function storeRadar(snapshot: RadarSnapshot): void {
  radarStore.set((current) => ({ ...current, [snapshot.repositoryId]: snapshot }));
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
  repositoriesStore.set((current) =>
    [...current.filter((existing) => existing.id !== repository.id), repository].sort((left, right) =>
      left.name.localeCompare(right.name)
    )
  );
  await refreshRadar(repository.id);
  return repository;
}

export async function initializeRepository(path: string): Promise<Repository> {
  const repository = await requireClient().initializeRepository(path);
  repositoriesStore.set((current) =>
    [...current.filter((existing) => existing.id !== repository.id), repository].sort((left, right) =>
      left.name.localeCompare(right.name)
    )
  );
  await refreshRadar(repository.id);
  return repository;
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

export function forgetAgent(id: string): void {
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
  forgetPendingInputs(id);
}

export async function loadLaneDeletion(repositoryId: string, laneId: string): Promise<LaneDeletionPreview> {
  return requireClient().getLaneDeletion(repositoryId, laneId);
}

export async function deleteLane(repositoryId: string, laneId: string, request: DeleteLaneRequest): Promise<LaneDeletionResult> {
  const result = await requireClient().deleteLane(repositoryId, laneId, request);
  await Promise.all([refreshRadar(repositoryId).catch(() => undefined), refreshAgents()]);
  return result;
}

export async function cancelLaneDeletion(repositoryId: string, laneId: string): Promise<void> {
  await requireClient().cancelLaneDeletion(repositoryId, laneId);
  await refreshAgents();
}

export async function startAgent(request: StartAgentRequest): Promise<AgentSession> {
  const session = await requireClient().startAgent(request);
  storeAgent(session);
  return session;
}

export async function sendPrompt(id: string, prompt: string, attachmentIds: string[] = []): Promise<void> {
  storeAgent(await requireClient().sendMessage(id, prompt, attachmentIds));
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
    const live = (agentEventsStore.get()[id] ?? []).filter((event) => event.sequence > (tail.at(-1)?.sequence ?? 0));
    setHistory(id, mergeEvents(tail, live), tail.length === limit);
  });
}

export function loadOlderAgentEvents(id: string): Promise<void> {
  return once(olderLoads, id, async () => {
    const first = agentEventsStore.get()[id]?.[0]?.sequence;
    if (first === undefined || !agentHistoryStore.get()[id]?.hasOlder) {
      return;
    }

    const page = await requireClient().getAgentEventsBefore(id, first, EVENT_PAGE);
    setHistory(id, mergeEvents(agentEventsStore.get()[id] ?? [], page), page.length === EVENT_PAGE);
  });
}
