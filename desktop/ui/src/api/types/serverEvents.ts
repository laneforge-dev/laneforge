export const ServerEventTypes = {
  ready: "ready",
  radarUpdated: "radar.updated",
  agentEvent: "agent.event",
  agentUpdated: "agent.updated",
  pendingInputUpdated: "pending-input.updated"
} as const;

export interface ServerSentEvent {
  type: string;
  data: string;
}
