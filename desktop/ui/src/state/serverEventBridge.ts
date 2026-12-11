import type { AgentEvent, AgentSession } from "../api/types/agents";
import type { AgentMedia } from "../api/types/media";
import type { AgentDeleted } from "../api/types/laneDeletions";
import type { PendingInput } from "../api/types/pendingInputs";
import type { GetPluginsResponse } from "../api/types/plugins";
import { publishMediaUpdate } from "../features/agent/media/mediaUpdates";
import type { RadarSnapshot } from "../api/types/radar";
import type { UsageLimitsSnapshot } from "../api/types/usageLimits";
import { ServerEventTypes, type ServerSentEvent } from "../api/types/serverEvents";
import { notifyPendingInput, notifyUnreadResponse } from "../features/pendingInputs/attentionNotifier";
import { isNewUnreadResponse } from "../features/pendingInputs/unreadResponses";
import { newOverlaps } from "../features/radar/overlapChanges";
import { notifyOverlaps } from "../features/radar/overlapNotifier";
import { loadPlugins, storePlugins } from "../features/plugins/pluginsStore";
import { loadUsageLimits, storeUsageLimitsSnapshot, usageLimitsStore } from "../features/usageLimits/usageLimitsStore";
import { forgetAgent, refreshAgents, refreshRepositories, storeAgent, storeRadar } from "./actions";
import { refreshPendingInputs, storePendingInput } from "./pendingInputs";
import { mergeEvents } from "./mergeEvents";
import { loadResponseEvent } from "./responseEvent";
import { agentEventsStore, agentsStore, radarStore, repositoriesStore } from "./stores";

let connectedBefore = false;

export function handleServerEvent(event: ServerSentEvent): void {
  switch (event.type) {
    case ServerEventTypes.ready:
      void refreshPendingInputs().catch(() => undefined);
      if (connectedBefore) {
        void refreshAgents();
        void refreshRepositories();
        if (usageLimitsStore.get().loaded) {
          void loadUsageLimits();
        }
        void loadPlugins();
      }

      connectedBefore = true;
      break;
    case ServerEventTypes.radarUpdated:
      applyRadar(JSON.parse(event.data) as RadarSnapshot);
      break;
    case ServerEventTypes.agentUpdated:
      applyAgent(JSON.parse(event.data) as AgentSession);
      break;
    case ServerEventTypes.agentDeleted:
      forgetAgent((JSON.parse(event.data) as AgentDeleted).id);
      break;
    case ServerEventTypes.agentEvent:
      applyAgentEvent(JSON.parse(event.data) as AgentEvent);
      break;
    case ServerEventTypes.pendingInputUpdated: {
      const input = JSON.parse(event.data) as PendingInput;
      if (storePendingInput(input)) {
        void notifyPendingInput(input).catch(() => undefined);
      }
      break;
    }
    case ServerEventTypes.usageLimitsUpdated:
      storeUsageLimitsSnapshot(JSON.parse(event.data) as UsageLimitsSnapshot);
      break;
    case ServerEventTypes.agentMediaUpdated:
      publishMediaUpdate(JSON.parse(event.data) as AgentMedia);
      break;
    case ServerEventTypes.pluginsUpdated:
      storePlugins((JSON.parse(event.data) as GetPluginsResponse).plugins);
      break;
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
  storeRadar(snapshot);
  const repository = repositoriesStore.get().find((candidate) => candidate.id === snapshot.repositoryId);
  if (repository && added.length > 0) {
    void notifyOverlaps(repository.name, added);
  }
}

function applyAgentEvent(event: AgentEvent): void {
  agentEventsStore.set((current) =>
    current[event.sessionId] ? { ...current, [event.sessionId]: mergeEvents(current[event.sessionId], [event]) } : current
  );
}
