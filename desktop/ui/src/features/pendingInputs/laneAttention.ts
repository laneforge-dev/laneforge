import type { AgentSession } from "../../api/types/agents";
import type { PendingInput, PendingInputKind } from "../../api/types/pendingInputs";
import type { LaneEntry } from "../repositories/laneModel";

export interface LaneAttention {
  key: string;
  lane: LaneEntry;
  inputs: PendingInput[];
  responses: AgentSession[];
  oldest: string;
}

const kindPhrases: Record<PendingInputKind, string> = {
  Approval: "waits for approval",
  Question: "has a question",
  Elicitation: "has a question",
  Plan: "waits for a plan review"
};

export function attentionPhrase(attention: LaneAttention): string {
  const first = attention.inputs[0];
  return first ? kindPhrases[first.kind] : "has a response ready";
}

export function laneAttention(
  inputs: PendingInput[],
  responses: AgentSession[],
  lanes: Map<string, LaneEntry>
): LaneAttention[] {
  const groups = new Map<string, LaneAttention>();
  const groupFor = (sessionId: string, at: string) => {
    const lane = lanes.get(sessionId);
    if (!lane) {
      return undefined;
    }

    const key = `${lane.repositoryId}:${lane.id}`;
    const group = groups.get(key) ?? { key, lane, inputs: [], responses: [], oldest: at };
    group.oldest = at < group.oldest ? at : group.oldest;
    groups.set(key, group);
    return group;
  };

  for (const input of [...inputs].sort((left, right) => left.createdAt.localeCompare(right.createdAt))) {
    groupFor(input.sessionId, input.createdAt)?.inputs.push(input);
  }

  for (const response of responses) {
    groupFor(response.id, response.updatedAt)?.responses.push(response);
  }

  return [...groups.values()].sort(
    (left, right) =>
      Number(right.inputs.length > 0) - Number(left.inputs.length > 0)
      || left.oldest.localeCompare(right.oldest)
      || left.key.localeCompare(right.key)
  );
}
