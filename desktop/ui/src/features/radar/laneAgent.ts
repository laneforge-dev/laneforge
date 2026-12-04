import type { AgentSession } from "../../api/types/agents";
import type { Lane } from "../../api/types/radar";

function isUnder(path: string, root: string): boolean {
  const normalized = root.replace(/\/+$/, "");
  return path === normalized || path.startsWith(`${normalized}/`);
}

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
