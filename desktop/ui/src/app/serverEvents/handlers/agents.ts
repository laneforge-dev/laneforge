import type { AgentAvailabilityChanged } from "../../../api/types/agentCatalog";
import type { AgentEventAdded, AgentEventsAppended, AgentMessageUpdated, AgentSessionChanged } from "../../../api/types/agents";
import type { AgentDeleted } from "../../../api/types/laneDeletions";
import type { AgentMediaUpdated } from "../../../api/types/media";
import { ServerEventTypes } from "../../../api/types/serverEvents";
import { storeAgentEntry } from "../../../domain/agentCatalog/agentCatalogStore";
import { publishMediaUpdate } from "../../../features/agent/media/mediaUpdates";
import { forgetAgent, openAgentEvents, storeAgent, storeQueuedMessage } from "../../../state/actions";
import { queueAgentEvent } from "../../../state/eventBatcher";
import { runAgentChanged } from "../../../state/serverEvents";
import { agentEventsStore, agentsStore } from "../../../state/stores";
import { payloadHandler } from "../serverEventHandler";

export const agentEventHandler = payloadHandler<AgentEventAdded>(ServerEventTypes.agentEvent, (added) =>
  queueAgentEvent(added.sessionId, added.event)
);

export const agentEventsAppendedHandler = payloadHandler<AgentEventsAppended>(ServerEventTypes.agentEventsAppended, (appended) =>
  agentEventsStore.get()[appended.sessionId] ? openAgentEvents(appended.sessionId) : undefined
);

export const agentUpdatedHandler = payloadHandler<AgentSessionChanged>(ServerEventTypes.agentUpdated, ({ session }) => {
  const previous = agentsStore.get()[session.id];
  storeAgent(session);
  runAgentChanged(previous, session);
});

export const agentDeletedHandler = payloadHandler<AgentDeleted>(ServerEventTypes.agentDeleted, (deleted) => forgetAgent(deleted.sessionId));

export const agentMessageUpdatedHandler = payloadHandler<AgentMessageUpdated>(ServerEventTypes.agentMessageUpdated, storeQueuedMessage);

export const agentMediaUpdatedHandler = payloadHandler<AgentMediaUpdated>(ServerEventTypes.agentMediaUpdated, (update) =>
  publishMediaUpdate(update.media)
);

export const agentAvailabilityChangedHandler = payloadHandler<AgentAvailabilityChanged>(ServerEventTypes.agentAvailabilityChanged, (changed) =>
  storeAgentEntry(changed.agent)
);
