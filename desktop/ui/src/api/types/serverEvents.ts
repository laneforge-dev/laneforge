export const ServerEventTypes = {
  ready: "ready",
  resync: "resync",
  radarUpdated: "radar.updated",
  repositoryRemoved: "repository.removed",
  agentEvent: "agent.event",
  agentEventsAppended: "agent.events-appended",
  agentUpdated: "agent.updated",
  agentMediaUpdated: "agent.media-updated",
  agentDeleted: "agent.deleted",
  agentMessageUpdated: "agent.message-updated",
  pendingInputUpdated: "pending-input.updated",
  usageLimitsUpdated: "usage-limits.updated",
  agentAvailabilityChanged: "agent.availability-changed",
  settingsChanged: "settings.changed",
  budgetReached: "budget.reached"
} as const;

export interface ServerSentEvent {
  id: string | null;
  type: string;
  data: string;
}

export interface ReadyEvent {
  serverTime: string;
  resumed: boolean;
}
