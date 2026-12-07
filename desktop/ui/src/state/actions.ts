import type { AgentMode, AgentSession, StartAgentRequest } from "../api/types/agents";
import type { RadarSnapshot } from "../api/types/radar";
import type { RepositoryBranches } from "../api/types/repositories";
import type { Settings } from "../api/types/settings";
import { refreshPendingInputs } from "./pendingInputs";
import { mergeEvents } from "./mergeEvents";
import {
  agentEventsStore,
  agentsStore,
  radarStore,
  repositoriesStore,
  requireClient,
  settingsStore
} from "./stores";

const EVENT_PAGE = 500;
const completeHistories = new Set<string>();

export async function loadInitialData(): Promise<void> {
  const results = await Promise.allSettled([
    refreshRepositories(),
    refreshAgents(),
    refreshSettings(),
    refreshPendingInputs()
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
  storeRadar(await requireClient().getRadar(repositoryId));
}

export function storeRadar(snapshot: RadarSnapshot): void {
  radarStore.set((current) => ({ ...current, [snapshot.repositoryId]: snapshot }));
}

export async function refreshAgents(): Promise<void> {
  const knownAtStart = new Set(Object.keys(agentsStore.get()));
  const sessions = await requireClient().getAgents();
  const snapshotIds = new Set(sessions.map((session) => session.id));
  agentsStore.set((current) => {
    const merged: Record<string, AgentSession> = {};
    for (const session of sessions) {
      const existing = current[session.id];
      merged[session.id] = existing && existing.revision >= session.revision ? existing : session;
    }

    for (const existing of Object.values(current)) {
      if (snapshotIds.has(existing.id)) {
        continue;
      }

      if (!knownAtStart.has(existing.id)) {
        merged[existing.id] = existing;
      }
    }

    return merged;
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

export async function saveSettings(settings: Settings): Promise<Settings> {
  const saved = await requireClient().updateSettings(settings);
  settingsStore.set(saved);
  return saved;
}

export async function registerRepository(path: string, baseBranch?: string): Promise<void> {
  const repository = await requireClient().registerRepository({ path, baseBranch: baseBranch || null });
  repositoriesStore.set((current) =>
    [...current.filter((existing) => existing.id !== repository.id), repository].sort((left, right) =>
      left.name.localeCompare(right.name)
    )
  );
  await refreshRadar(repository.id);
}

export async function removeRepository(id: string): Promise<void> {
  await requireClient().removeRepository(id);
  repositoriesStore.set((current) => current.filter((repository) => repository.id !== id));
  radarStore.set((current) => Object.fromEntries(Object.entries(current).filter(([key]) => key !== id)));
  await refreshAgents();
}

export async function removeLane(repositoryId: string, laneId: string, deleteFromDisk: boolean): Promise<void> {
  await requireClient().removeLane(repositoryId, laneId, deleteFromDisk);
  await Promise.all([refreshRadar(repositoryId), refreshAgents()]);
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

export async function loadAgentEventTail(id: string, limit: number): Promise<void> {
  if (completeHistories.has(id)) {
    return;
  }

  const tail = await requireClient().getAgentEventTail(id, limit);
  agentEventsStore.set((current) => ({ ...current, [id]: mergeEvents(current[id] ?? [], tail) }));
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

export async function loadAgentEvents(id: string): Promise<void> {
  const client = requireClient();
  let after = completeHistories.has(id) ? (agentEventsStore.get()[id]?.at(-1)?.sequence ?? 0) : 0;
  for (;;) {
    const page = await client.getAgentEvents(id, after, EVENT_PAGE);
    agentEventsStore.set((current) => ({ ...current, [id]: mergeEvents(current[id] ?? [], page) }));
    if (page.length < EVENT_PAGE) {
      completeHistories.add(id);
      return;
    }

    after = page[page.length - 1].sequence;
  }
}
