import type { AgentSession } from "../../api/types/agents";
import type { RadarSnapshot } from "../../api/types/radar";
import { folderName } from "../../lib/format";

export function laneBranch(session: AgentSession, radar: Record<string, RadarSnapshot>): string {
  if (session.repositoryId && session.laneId) {
    const lane = radar[session.repositoryId]?.lanes.find((candidate) => candidate.id === session.laneId);
    if (lane) {
      return lane.branch ?? lane.name;
    }
  }

  for (const snapshot of Object.values(radar)) {
    const lane = snapshot.lanes.find((candidate) => candidate.worktreePath && session.cwd.startsWith(candidate.worktreePath));
    if (lane) {
      return lane.branch ?? lane.name;
    }
  }

  return folderName(session.cwd);
}
