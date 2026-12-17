import type { AgentAvailabilityChanged } from "../api/types/agentCatalog";
import type { AgentEventAdded, AgentEventsAppended, AgentSession, AgentSessionChanged } from "../api/types/agents";
import type { BudgetReached } from "../api/types/costs";
import type { AgentMediaUpdated } from "../api/types/media";
import type { AgentDeleted } from "../api/types/laneDeletions";
import type { PendingInputUpdated } from "../api/types/pendingInputs";
import type { RadarSnapshot, RadarUpdated, RepositoryRemoved } from "../api/types/radar";
import type { UsageLimitsUpdated } from "../api/types/usageLimits";
import { ServerEventTypes, type ReadyEvent, type ServerSentEvent } from "../api/types/serverEvents";
import { loadAgentCatalog, storeAgentEntry } from "../features/agentCatalog/agentCatalogStore";
import { publishMediaUpdate } from "../features/agent/media/mediaUpdates";
import { showBudgetReached } from "../features/costs/budgetReachedToast";
import { notifyPendingInput, notifyUnreadResponse } from "../features/pendingInputs/attentionNotifier";
import { isNewUnreadResponse } from "../features/pendingInputs/unreadResponses";
import { newOverlaps } from "../features/radar/overlapChanges";
import { notifyOverlaps } from "../features/radar/overlapNotifier";
import { loadUsageLimits, storeUsageLimitsSnapshot, usageLimitsStore } from "../features/usageLimits/usageLimitsStore";
import { forgetAgent, forgetRepository, openAgentEvents, refreshAgents, refreshRepositories, refreshSettings, storeAgent, storeRadarUpdate } from "./actions";
import { refreshPendingInputs, storePendingInput } from "./pendingInputs";
import { mergeEvents } from "./mergeEvents";
import { loadResponseEvent } from "./responseEvent";
import { agentEventsStore, agentsStore, radarStore, repositoriesStore } from "./stores";

let connectedBefore = false;

function parse<T>(event: ServerSentEvent): T | null {
  try {
    return JSON.parse(event.data) as T;
  } catch {
    return null;
  }
}

export function handleServerEvent(event: ServerSentEvent): void {
  switch (event.type) {
    case ServerEventTypes.ready: {
      const ready = parse<ReadyEvent>(event);
      if (!ready?.resumed) {
        void refreshPendingInputs().catch(() => undefined);
        if (connectedBefore) {
          resynchronize();
        }
      }

      connectedBefore = true;
      break;
    }
    case ServerEventTypes.resync:
      void refreshPendingInputs().catch(() => undefined);
      resynchronize();
      break;
    case ServerEventTypes.radarUpdated: {
      const update = parse<RadarUpdated>(event);
      if (update) {
        applyRadar(update.snapshot);
      }
      break;
    }
    case ServerEventTypes.repositoryRemoved: {
      const removed = parse<RepositoryRemoved>(event);
      if (removed) {
        forgetRepository(removed.repositoryId);
      }
      break;
    }
    case ServerEventTypes.agentUpdated: {
      const changed = parse<AgentSessionChanged>(event);
      if (changed) {
        applyAgent(changed.session);
      }
      break;
    }
    case ServerEventTypes.agentDeleted: {
      const deleted = parse<AgentDeleted>(event);
      if (deleted) {
        forgetAgent(deleted.sessionId);
      }
      break;
    }
    case ServerEventTypes.agentEvent: {
      const added = parse<AgentEventAdded>(event);
      if (added) {
        applyAgentEvent(added);
      }
      break;
    }
    case ServerEventTypes.agentEventsAppended: {
      const appended = parse<AgentEventsAppended>(event);
      if (appended && agentEventsStore.get()[appended.sessionId]) {
        void openAgentEvents(appended.sessionId).catch(() => undefined);
      }
      break;
    }
    case ServerEventTypes.pendingInputUpdated: {
      const update = parse<PendingInputUpdated>(event);
      if (update && storePendingInput(update.input)) {
        void notifyPendingInput(update.input).catch(() => undefined);
      }
      break;
    }
    case ServerEventTypes.usageLimitsUpdated: {
      const update = parse<UsageLimitsUpdated>(event);
      if (update) {
        storeUsageLimitsSnapshot(update.snapshot);
      }
      break;
    }
    case ServerEventTypes.agentMediaUpdated: {
      const update = parse<AgentMediaUpdated>(event);
      if (update) {
        publishMediaUpdate(update.media);
      }
      break;
    }
    case ServerEventTypes.agentAvailabilityChanged: {
      const changed = parse<AgentAvailabilityChanged>(event);
      if (changed) {
        storeAgentEntry(changed.agent);
      }
      break;
    }
    case ServerEventTypes.settingsChanged:
      void refreshSettings().catch(() => undefined);
      break;
    case ServerEventTypes.budgetReached: {
      const reached = parse<BudgetReached>(event);
      if (reached) {
        showBudgetReached(reached);
      }
      break;
    }
  }
}

function resynchronize(): void {
  void refreshAgents().catch(() => undefined);
  void refreshRepositories().catch(() => undefined);
  void refreshSettings().catch(() => undefined);
  if (usageLimitsStore.get().loaded) {
    void loadUsageLimits();
  }
  void loadAgentCatalog();
  for (const sessionId of Object.keys(agentEventsStore.get())) {
    void openAgentEvents(sessionId).catch(() => undefined);
  }
}

function applyAgent(session: AgentSession): void {
  const previous = agentsStore.get()[session.id];
  storeAgent(session);
  if (isNewUnreadResponse(previous, session)) {
    void loadResponseEvent(session.id, session.lastResponseSequence ?? null)
      .catch(() => null)
      .then((response) => notifyUnreadResponse(session, response?.text ?? null))
      .catch(() => undefined);
  }
}

function applyRadar(snapshot: RadarSnapshot): void {
  const added = newOverlaps(radarStore.get()[snapshot.repositoryId], snapshot);
  storeRadarUpdate(snapshot);
  const repository = repositoriesStore.get().find((candidate) => candidate.id === snapshot.repositoryId);
  if (repository && added.length > 0) {
    void notifyOverlaps(repository.name, added);
  }
}

function applyAgentEvent({ sessionId, event }: AgentEventAdded): void {
  agentEventsStore.set((current) =>
    current[sessionId] ? { ...current, [sessionId]: mergeEvents(current[sessionId], [event]) } : current
  );
}
