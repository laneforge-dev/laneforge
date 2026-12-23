import { queryRows } from "./database";
import type { Sandbox } from "./sandbox";

export interface SessionRow {
  id: string;
  kind: string;
  agent_id: string;
  lane_id: string | null;
  status: string;
  total_cost_usd: number;
  archived_at: string | null;
  external_session_id: string | null;
  last_response_sequence: number | null;
  reviewed_sequence: number | null;
}

export interface LaneRow {
  id: string;
  name: string;
  branch: string;
  worktree_path: string;
}

export function rows(sandbox: Sandbox) {
  const database = sandbox.databasePath;
  return {
    query: <T>(sql: string, ...parameters: (string | number | null)[]) => queryRows<T>(database, sql, ...parameters),
    sessionsInLane: (branch: string) =>
      queryRows<SessionRow>(database, "select s.* from agent_sessions s join lanes l on l.id = s.lane_id where l.branch = ?", branch),
    lane: (branch: string) => queryRows<LaneRow>(database, "select id, name, branch, worktree_path from lanes where branch = ?", branch)[0],
    sessionByExternalId: (externalId: string) =>
      queryRows<SessionRow>(database, "select * from agent_sessions where external_session_id = ?", externalId)[0],
    resolvedInputs: () =>
      queryRows<{ decision: string; tool_name: string }>(database, "select decision, tool_name from resolved_pending_inputs where tool_name is not null")
  };
}
