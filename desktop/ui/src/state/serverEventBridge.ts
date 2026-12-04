import type { AgentEvent, AgentSession } from "../api/types/agents";
import type { PendingInput } from "../api/types/pendingInputs";
import type { RadarSnapshot } from "../api/types/radar";
import { ServerEventTypes, type ServerSentEvent } from "../api/types/serverEvents";
import { notifyPendingInput } from "../features/pendingInputs/pendingInputNotifier";
import { newOverlaps } from "../features/radar/overlapChanges";
import { notifyOverlaps } from "../features/radar/overlapNotifier";
import { refreshAgents, refreshRepositories, storeAgent, storeRadar } from "./actions";
import { refreshPendingInputs, storePendingInput } from "./pendingInputs";
import { mergeEvents } from "./mergeEvents";
import { agentEventsStore, radarStore, repositoriesStore } from "./stores";

let connectedBefore = false;

export function handleServerEvent(event: ServerSentEvent): void {
  switch (event.type) {
    case ServerEventTypes.ready:
      void refreshPendingInputs().catch(() => undefined);
      if (connectedBefore) {
        void refreshAgents();
        void refreshRepositories();
      }

      connectedBefore = true;
      break;
    case ServerEventTypes.radarUpdated:
      applyRadar(JSON.parse(event.data) as RadarSnapshot);
      break;
    case ServerEventTypes.agentUpdated:
      storeAgent(JSON.parse(event.data) as AgentSession);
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
