import { describe, expect, it } from "vitest";
import type { PendingInput } from "../../api/types/pendingInputs";
import type { LaneEntry } from "../repositories/laneModel";
import { session } from "../../test/fixtures";
import { attentionPhrase, laneAttention } from "./laneAttention";

function laneEntry(id: string): LaneEntry {
  return { repositoryId: "repo-1", repositoryName: "api", id, name: id, branch: id, isMain: false, radarLane: null, runs: [], status: "waiting", archived: false };
}

function input(id: string, sessionId: string, kind: PendingInput["kind"], createdAt: string): PendingInput {
  return {
    id,
    sessionId,
    kind,
    source: "Managed",
    status: "Open",
    title: id,
    detail: null,
    reason: null,
    toolName: null,
    toolUseId: null,
    toolInput: null,
    questions: [],
    laneId: "lane-1",
    action: "RunCommand",
    workingDirectory: null,
    canAllowForSession: false,
    isSubagent: false,
    createdAt,
    resolvedAt: null,
    decision: null
  };
}

describe("laneAttention", () => {
  const first = laneEntry("first");
  const second = laneEntry("second");
  const third = laneEntry("third");
  const lanes = new Map([
    ["run-a", first],
    ["run-b", first],
    ["run-c", second],
    ["run-d", third]
  ]);

  it("groups_requests_and_responses_by_lane_with_decisions_first", () => {
    const groups = laneAttention(
      [
        input("plan", "run-c", "Plan", "2026-11-23T10:05:00Z"),
        input("approval", "run-b", "Approval", "2026-11-23T10:01:00Z"),
        input("question", "run-a", "Question", "2026-11-23T10:03:00Z"),
        input("lost", "run-x", "Approval", "2026-11-23T09:00:00Z")
      ],
      [session({ id: "run-d", updatedAt: "2026-11-23T08:00:00Z" }), session({ id: "run-a", updatedAt: "2026-11-23T10:00:00Z" })],
      lanes
    );

    expect(groups.map((group) => [group.lane.id, group.inputs.map((item) => item.id), group.responses.map((run) => run.id)])).toEqual([
      ["first", ["approval", "question"], ["run-a"]],
      ["second", ["plan"], []],
      ["third", [], ["run-d"]]
    ]);
    expect(groups.map(attentionPhrase)).toEqual(["waits for approval", "waits for a plan review", "has a response ready"]);
  });
});
