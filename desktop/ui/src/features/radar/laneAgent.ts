import type { AgentSession } from "../../api/types/agents";
import type { Lane } from "../../api/types/radar";

export function laneAgent(lane: Lane, sessions: AgentSession[]): AgentSession | null {
  if (lane.kind === "Main") {
    return null;
  }

  return (
    sessions
      .filter((session) => session.laneId === lane.id)
      .sort((left, right) => Date.parse(right.updatedAt) - Date.parse(left.updatedAt))[0] ?? null
  );
}
