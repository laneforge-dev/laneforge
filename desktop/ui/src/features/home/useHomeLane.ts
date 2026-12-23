import { useMemo } from "react";
import type { AgentSession } from "../../api/types/agents";
import type { PendingInput } from "../../api/types/pendingInputs";
import { currentRun, type LaneEntry } from "../../domain/lanes/laneModel";
import { useLane } from "../../domain/lanes/useRepositoryLanes";
import type { AttentionItem } from "../../domain/pendingInputs/attentionItems";
import { useLaneAttention, useLaneConflicts } from "../../domain/pendingInputs/attentionStore";
import type { WorkspaceConflict } from "../../domain/pendingInputs/workspaceConflicts";
import { requestedInputs } from "./homeLanes";

interface HomeLane {
  lane: LaneEntry | undefined;
  run: AgentSession | undefined;
  inputs: PendingInput[];
  attention: AttentionItem[];
  conflicts: WorkspaceConflict[];
}

export function useHomeLane(key: string): HomeLane {
  const lane = useLane(key);
  const attention = useLaneAttention(key);
  const conflicts = useLaneConflicts(key);
  const inputs = useMemo(() => requestedInputs(attention), [attention]);
  const run = lane && currentRun(lane, new Set(inputs.map((input) => input.sessionId)));
  return { lane, run, inputs, attention, conflicts };
}
