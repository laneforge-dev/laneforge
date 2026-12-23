import { describe, expect, it } from "vitest";
import type { Repository } from "../../api/types/repositories";
import { lane, session, snapshot } from "../../test/fixtures";
import { activeLanes, allRepositoryLanes, currentRun, findLane, laneBySession, matchesLane, sessionLane } from "./laneModel";

const api: Repository = { id: "repo-1", name: "api", path: "/code/api", baseBranch: "main", mainLaneId: "main-repo-1", registeredAt: "" };
const web: Repository = { id: "repo-2", name: "web", path: "/code/web", baseBranch: "main", mainLaneId: "main-repo-2", registeredAt: "" };

const radar = {
  "repo-1": snapshot({
    repositoryId: "repo-1",
    lanes: [
      lane({ id: "oauth", name: "oauth", branch: "lf/oauth", worktreePath: "/code/api/.claude/worktrees/oauth" }),
      lane({ id: "retry", name: "retry", branch: "lf/retry", worktreePath: "/lanes/api/retry" }),
      lane({ id: "empty", name: "empty", branch: "lf/empty", worktreePath: null, kind: "Branch" })
    ]
  }),
  "repo-2": snapshot({ repositoryId: "repo-2", lanes: [lane({ id: "ui", name: "ui", branch: "lf/ui", worktreePath: "/lanes/web/ui" })] })
};

function lanesOf(sessions = [] as ReturnType<typeof session>[], pending: string[] = []) {
  return allRepositoryLanes([web, api], radar, sessions, new Set(pending));
}

describe("laneModel", () => {
  it("groups_runs_into_lanes_by_lane_id_and_keeps_lanes_without_runs", () => {
    const groups = lanesOf([
      session({ id: "first", laneId: "oauth", cwd: "/code/api/.claude/worktrees/oauth", createdAt: "2026-11-01T00:00:00Z" }),
      session({ id: "second", laneId: "oauth", cwd: "/code/api/.claude/worktrees/oauth/src", createdAt: "2026-11-02T00:00:00Z" }),
      session({ id: "retry", laneId: "retry", cwd: "/lanes/api/retry" })
    ]);

    const [apiLanes, webLanes] = groups;
    expect(apiLanes.repository.name).toBe("api");
    expect(webLanes.repository.name).toBe("web");
    expect(apiLanes.lanes.map((entry) => [entry.name, entry.runs.map((run) => run.id)])).toEqual([
      ["oauth", ["first", "second"]],
      ["retry", ["retry"]],
      ["empty", []]
    ]);
  });

  it("shows_the_main_lane_only_when_it_holds_sessions", () => {
    expect(lanesOf()[0].lanes.some((entry) => entry.isMain)).toBe(false);
    expect(lanesOf()[0].mainLane?.runs).toEqual([]);

    const groups = lanesOf([session({ id: "imported", kind: "Observed", laneId: "main-repo-1", cwd: "/code/api/src" })]);

    const main = groups[0].lanes[0];
    expect(main).toMatchObject({ id: "main-repo-1", name: "main", isMain: true, branch: "main" });
    expect(main.runs.map((run) => run.id)).toEqual(["imported"]);
  });

  it("hides_sessions_outside_registered_repositories", () => {
    const groups = lanesOf([session({ id: "scratch", repositoryId: "repo-gone", laneId: "lane-gone", cwd: "/tmp/regex" })]);

    expect(groups.flatMap((group) => group.lanes).flatMap((entry) => entry.runs)).toEqual([]);
    expect(sessionLane(session({ repositoryId: "repo-gone", laneId: "lane-gone", cwd: "/tmp/regex" }), [api, web], radar)).toEqual({ kind: "unregistered" });
  });

  it("hides_a_session_inside_a_registered_repository_until_it_is_imported", () => {
    const orphan = session({ id: "late", repositoryId: "repo-gone", laneId: "lane-gone", cwd: "/lanes/web/ui" });

    expect(sessionLane(orphan, [api, web], radar)).toEqual({ kind: "notImported", repositoryId: "repo-2" });
    expect(lanesOf([orphan])[1].lanes[0].runs).toEqual([]);
  });

  it("puts_an_imported_main_checkout_session_into_the_main_lane_and_a_worktree_session_into_its_branch_lane", () => {
    const groups = lanesOf([
      session({ id: "main-run", kind: "Observed", repositoryId: "repo-1", laneId: "main-repo-1", cwd: "/code/api" }),
      session({ id: "lane-run", kind: "Observed", repositoryId: "repo-2", laneId: "ui", cwd: "/lanes/web/ui/src" })
    ]);

    expect(groups[0].lanes.find((entry) => entry.isMain)?.runs.map((run) => run.id)).toEqual(["main-run"]);
    expect(groups[1].lanes.find((entry) => entry.id === "ui")?.runs.map((run) => run.id)).toEqual(["lane-run"]);
  });

  it("waits_for_the_radar_before_resolving_a_lane", () => {
    expect(sessionLane(session({ repositoryId: "repo-1", cwd: "/code/api" }), [api], {})).toEqual({ kind: "loading" });
    expect(allRepositoryLanes([api], {}, [], new Set())[0]).toMatchObject({ loading: true, lanes: [] });
  });

  it("keeps_runs_whose_lane_left_the_radar_in_their_own_lane", () => {
    const groups = lanesOf([session({ id: "old", laneId: "removed", cwd: "/lanes/api/removed" })]);

    expect(groups[0].lanes.at(-1)).toMatchObject({ id: "removed", name: "removed", radarLane: null });
    expect(sessionLane(session({ laneId: "removed", cwd: "/lanes/api/removed" }), [api], radar)).toMatchObject({ laneId: "removed", known: false });
  });

  it("orders_active_lanes_waiting_then_running_then_unread", () => {
    const groups = lanesOf(
      [
        session({ id: "unread", laneId: "retry", cwd: "/lanes/api/retry", lastResponseSequence: 4, reviewedSequence: 1 }),
        session({ id: "running", laneId: "ui", cwd: "/lanes/web/ui", repositoryId: "repo-2", status: "Running" }),
        session({ id: "waiting", laneId: "oauth", cwd: "/code/api/.claude/worktrees/oauth" }),
        session({ id: "idle", laneId: "main-repo-1", cwd: "/code/api", status: "Idle" })
      ],
      ["waiting"]
    );

    expect(activeLanes(groups, new Set()).map((entry) => [entry.name, entry.status])).toEqual([
      ["oauth", "waiting"],
      ["ui", "running"],
      ["retry", "unread"]
    ]);
  });

  it("marks_a_lane_archived_only_when_every_run_is_archived", () => {
    const archived = "2026-11-24T00:00:00Z";
    const groups = lanesOf([
      session({ id: "a", laneId: "retry", cwd: "/lanes/api/retry", archivedAt: archived, status: "Running" }),
      session({ id: "b", laneId: "oauth", cwd: "/code/api/.claude/worktrees/oauth", archivedAt: archived }),
      session({ id: "c", laneId: "oauth", cwd: "/code/api/.claude/worktrees/oauth" })
    ]);

    const byName = new Map(groups[0].lanes.map((entry) => [entry.name, entry]));
    expect(byName.get("retry")).toMatchObject({ archived: true, status: "idle" });
    expect(byName.get("oauth")?.archived).toBe(false);
    expect(byName.get("empty")?.archived).toBe(false);
    expect(activeLanes(groups, new Set())).toEqual([]);
  });

  it("marks_an_empty_lane_archived_from_its_lane_state", () => {
    const archived = "2026-11-24T00:00:00Z";
    const withArchivedLane = {
      ...radar,
      "repo-1": snapshot({
        repositoryId: "repo-1",
        lanes: radar["repo-1"].lanes.map((candidate) =>
          candidate.name === "empty" ? { ...candidate, archivedAt: archived } : candidate
        )
      })
    };

    const group = allRepositoryLanes([api], withArchivedLane, [], new Set())[0];

    expect(group.lanes.find((candidate) => candidate.name === "empty")?.archived).toBe(true);
  });

  it("finds_the_main_lane_by_the_repository_main_lane_id", () => {
    const withMain = {
      ...radar,
      "repo-1": snapshot({ lanes: [...radar["repo-1"].lanes, lane({ id: "main-repo-1", name: "main", kind: "Main", worktreePath: "/code/api" })] })
    };
    const group = allRepositoryLanes([api], withMain, [], new Set())[0];

    expect(findLane(group, "main-repo-1")?.isMain).toBe(true);
    expect(findLane(group, "main-repo-1")?.radarLane?.id).toBe("main-repo-1");
    expect(group.lanes.some((entry) => entry.id === "main-repo-1")).toBe(false);
    expect(findLane(group, "retry")?.name).toBe("retry");
  });

  it("matches_lanes_by_name_branch_repository_and_run_title", () => {
    const entry = lanesOf([session({ laneId: "retry", cwd: "/lanes/api/retry", title: "Backoff for retries" })])[0].lanes[1];

    expect(matchesLane(entry, "RETRY")).toBe(true);
    expect(matchesLane(entry, "api")).toBe(true);
    expect(matchesLane(entry, "backoff")).toBe(true);
    expect(matchesLane(entry, "oauth")).toBe(false);
    expect(matchesLane(entry, "  ")).toBe(true);
  });

  it("maps_runs_to_their_lane_and_picks_the_run_that_waits_first", () => {
    const groups = lanesOf(
      [
        session({ id: "older", laneId: "retry", cwd: "/lanes/api/retry", createdAt: "2026-11-01T00:00:00Z" }),
        session({ id: "newer", laneId: "retry", cwd: "/lanes/api/retry", createdAt: "2026-11-02T00:00:00Z" }),
        session({ id: "outside", cwd: "/elsewhere", repositoryId: "repo-gone", laneId: "lane-gone" })
      ],
      ["older"]
    );
    const lanes = laneBySession(groups);
    const retry = lanes.get("older")!;

    expect(lanes.get("newer")).toBe(retry);
    expect(lanes.has("outside")).toBe(false);
    expect(currentRun(retry, new Set(["older"]))?.id).toBe("older");
    expect(currentRun(retry, new Set())?.id).toBe("newer");
  });

  it("shows_a_failed_turn_as_failed_and_keeps_its_unread_lane_in_the_active_list", () => {
    const groups = lanesOf([session({ id: "broken", status: "Failed", laneId: "retry", cwd: "/lanes/api/retry", lastResponseSequence: 4, reviewedSequence: 1 })]);

    expect(activeLanes(groups, new Set()).map((entry) => [entry.name, entry.status])).toEqual([["retry", "failed"]]);
  });

  it("keeps_a_lane_that_was_just_read_in_its_place", () => {
    const sessions = (reviewedSequence: number) => [
      session({ id: "first", laneId: "oauth", cwd: "/code/api/.claude/worktrees/oauth", lastResponseSequence: 4, reviewedSequence }),
      session({ id: "second", laneId: "retry", cwd: "/lanes/api/retry", lastResponseSequence: 4, reviewedSequence: 1 })
    ];
    const names = (reviewed: number, held: string[]) => activeLanes(lanesOf(sessions(reviewed)), new Set(held)).map((entry) => entry.name);

    expect(names(1, [])).toEqual(["oauth", "retry"]);
    expect(names(4, ["first"])).toEqual(["oauth", "retry"]);
    expect(names(4, [])).toEqual(["retry"]);
  });
});
