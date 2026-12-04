import type { AgentSession } from "../../api/types/agents";
import type { Lane } from "../../api/types/radar";
import { isUnder } from "../../lib/paths";

export function laneAgent(lane: Lane, sessions: AgentSession[]): AgentSession | null {
  if (!lane.worktreePath || lane.isMainWorktree) {
    return null;
  }

  const worktree = lane.worktreePath;
  return (
    sessions
      .filter((session) => isUnder(session.cwd, worktree))
      .sort((left, right) => Date.parse(right.updatedAt) - Date.parse(left.updatedAt))[0] ?? null
  );
}
