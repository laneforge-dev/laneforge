export const ServerEventTypes = {
  ready: "ready",
  radarUpdated: "radar.updated",
  agentEvent: "agent.event",
  agentUpdated: "agent.updated",
  agentMediaUpdated: "agent.media-updated",
  agentDeleted: "agent.deleted",
  agentMessageUpdated: "agent.message-updated",
  pendingInputUpdated: "pending-input.updated",
  usageLimitsUpdated: "usage-limits.updated",
  pluginsUpdated: "plugins.updated"
} as const;

export interface ServerSentEvent {
  type: string;
  data: string;
}
