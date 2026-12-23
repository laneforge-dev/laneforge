import { describe, expect, it } from "vitest";
import { changedFile, displayText, lane, mainLane, repository, session, snapshot } from "../../test/fixtures";
import { radarWithoutArchivedLanes, snapshotWithoutArchivedLanes } from "./archivedLanes";

const repo = repository();

function overlap(...laneIds: string[]) {
  return {
    path: "a.ts",
    risk: "High" as const,
    summary: displayText("Same lines."),
    lanes: laneIds.map((laneId) => ({ laneId, laneName: laneId, changeKind: "Modified" as const, committed: true, uncommitted: false }))
  };
}

const lanes = [
  mainLane({ changedFiles: [changedFile("a.ts")] }),
  lane({ id: "open", changedFiles: [changedFile("a.ts")] }),
  lane({ id: "empty-archived", archivedAt: "2026-12-01T00:00:00Z", changedFiles: [changedFile("a.ts")] }),
  lane({ id: "session-archived", changedFiles: [changedFile("a.ts")] })
];
const sessions = [
  session({ id: "s-1", laneId: "session-archived", archivedAt: "2026-12-01T00:00:00Z" }),
  session({ id: "s-2", laneId: "main-1", archivedAt: "2026-12-01T00:00:00Z" })
];

describe("archivedLanes", () => {
  it("drops_lanes_archived_themselves_or_through_their_sessions_and_keeps_main", () => {
    const active = snapshotWithoutArchivedLanes(repo, snapshot({ lanes }), sessions);

    expect(active.lanes.map((entry) => entry.id)).toEqual(["main-1", "open"]);
  });

  it("drops_overlaps_that_only_exist_with_an_archived_lane", () => {
    const active = snapshotWithoutArchivedLanes(
      repo,
      snapshot({ lanes, overlaps: [overlap("open", "empty-archived"), overlap("main-1", "open", "session-archived")] }),
      sessions
    );

    expect(active.overlaps.map((entry) => entry.lanes.map((entryLane) => entryLane.laneId))).toEqual([["main-1", "open"]]);
  });

  it("returns_the_same_snapshot_when_nothing_is_archived", () => {
    const current = snapshot({ lanes: [lane({ id: "open" })] });

    expect(radarWithoutArchivedLanes([repo], { [repo.id]: current }, [])[repo.id]).toBe(current);
  });
});
