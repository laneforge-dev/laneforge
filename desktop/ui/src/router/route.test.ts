import { describe, expect, it } from "vitest";
import { formatRoute, isLimitsLink, isRepositoriesRoute, laneRoute, parseRoute, redirectTarget, safeDecode, type Route } from "./route";

const sha = "a".repeat(40);

describe("route", () => {
  it.each<Route>([
    { name: "home" },
    { name: "home", filter: "needs-you" },
    { name: "tasks" },
    { name: "tasks", removed: "archive" },
    { name: "tasks", removed: "trash" },
    { name: "task", taskId: "task 1" },
    { name: "repositories", repositoryId: "r1", tab: "tasks" },
    { name: "repositories", repositoryId: "r1", tab: "overlap" },
    { name: "repositories", repositoryId: "r1", tab: "overlap", overlap: "conflicts" },
    { name: "repositories", repositoryId: "r1", tab: "overlap", overlap: "unchecked" },
    { name: "repositories", repositoryId: "r1", tab: "usage" },
    { name: "repositories", repositoryId: "r1", tab: "settings" },
    { name: "session", id: "a1" },
    { name: "session", id: "a1", event: 42 },
    { name: "repositories", repositoryId: null },
    { name: "repositories", repositoryId: "r1" },
    laneRoute("r1", "branch:lf/x"),
    { ...laneRoute("r1", "main"), event: 9 },
    { ...laneRoute("r1", "main"), run: "agent-1", event: 9 },
    laneRoute("r1", "branch:lf/x", "diff", "src/a b.ts"),
    laneRoute("r1", "worktree:/tmp/w", "diff"),
    { name: "revision", repositoryId: "r1", laneId: "branch:lf/x", kind: "commit", sha, path: "src/a b.ts" },
    { name: "revision", repositoryId: "r1", laneId: "branch:lf/x", kind: "stash", sha: "b".repeat(40), path: null },
    { name: "settings" },
    { name: "settings", page: "appearance" },
    { name: "settings", page: "agent-defaults" }
  ])("formatRoute_should_round_trip_%o", (route) => {
    expect(parseRoute(formatRoute(route))).toEqual(route);
  });

  it.each<[Route, string]>([
    [{ name: "home" }, "#/home"],
    [{ name: "home", filter: "needs-you" }, "#/home?filter=needs-you"],
    [{ name: "tasks" }, "#/tasks"],
    [{ name: "tasks", removed: "trash" }, "#/tasks/trash"],
    [{ name: "tasks", removed: "archive" }, "#/tasks/archive"],
    [{ name: "task", taskId: "t-1" }, "#/tasks/t-1"],
    [{ name: "repositories", repositoryId: "r1", tab: "overlap" }, "#/repositories/r1/overlap"],
    [{ name: "repositories", repositoryId: "r1", tab: "usage" }, "#/repositories/r1/usage"],
    [{ name: "repositories", repositoryId: "r1", tab: "overlap", overlap: "files" }, "#/repositories/r1/overlap?overlap=files"],
    [{ name: "session", id: "a1" }, "#/sessions/a1"],
    [{ name: "repositories", repositoryId: null }, "#/repositories"],
    [{ name: "repositories", repositoryId: "r1" }, "#/repositories/r1"],
    [laneRoute("r1", "lane-1"), "#/repositories/r1/lanes/lane-1"],
    [{ ...laneRoute("r1", "lane-1"), event: 3 }, "#/repositories/r1/lanes/lane-1?event=3"],
    [{ ...laneRoute("r1", "lane-1"), run: "agent-1", event: 3 }, "#/repositories/r1/lanes/lane-1?run=agent-1&event=3"],
    [laneRoute("r1", "lane-1", "diff"), "#/repositories/r1/lanes/lane-1?view=diff"],
    [laneRoute("r1", "lane-1", "diff", "a.ts"), "#/repositories/r1/lanes/lane-1?view=diff&path=a.ts"],
    [{ name: "revision", repositoryId: "r1", laneId: "lane-1", kind: "commit", sha, path: null }, `#/repositories/r1/lanes/lane-1/commit/${sha}`],
    [{ name: "settings", page: "tools" }, "#/settings/tools"]
  ])("formatRoute_should_use_the_lane_paths_%o", (route, hash) => {
    expect(formatRoute(route)).toBe(hash);
  });

  it.each<[string, Route]>([
    ["#/home?filter=nope", { name: "home" }],
    ["#/cockpit", { name: "home" }],
    ["#/needs-you", { name: "home", filter: "needs-you" }],
    ["#/costs", { name: "home" }],
    ["#/optimization", { name: "home" }],
    ["#/limits", { name: "home" }],
    ["#/usage", { name: "home" }],
    ["#/usage/savings", { name: "home" }],
    ["#/sessions", { name: "repositories", repositoryId: null }],
    ["#/sessions?repo=r1", { name: "repositories", repositoryId: null }],
    ["#/sessions/a1", { name: "session", id: "a1" }],
    ["#/sessions/a1?event=7", { name: "session", id: "a1", event: 7 }],
    ["#/agents", { name: "repositories", repositoryId: null }],
    ["#/agent", { name: "repositories", repositoryId: null }],
    ["#/agent/a1", { name: "session", id: "a1" }],
    ["#/agent/a1?event=7", { name: "session", id: "a1", event: 7 }],
    ["#/radar", { name: "repositories", repositoryId: null }],
    ["#/radar/r1", { name: "repositories", repositoryId: "r1" }],
    ["#/diff/r1/branch%3Alf%2Fx?path=src%2Fa.ts", laneRoute("r1", "branch:lf/x", "diff", "src/a.ts")],
    ["#/diff/r1/lane-1", laneRoute("r1", "lane-1", "diff")],
    ["#/diff/r1", { name: "repositories", repositoryId: null }],
    [`#/commit/r1/lane-1/${sha}`, { name: "revision", repositoryId: "r1", laneId: "lane-1", kind: "commit", sha, path: null }],
    [`#/stash/r1/lane-1/${sha}?path=a.ts`, { name: "revision", repositoryId: "r1", laneId: "lane-1", kind: "stash", sha, path: "a.ts" }],
    ["#/commit/r1/lane-1", { name: "repositories", repositoryId: null }],
    ["#/repositories/r1/lanes", { name: "repositories", repositoryId: "r1" }],
    ["#/repositories/r1/lanes/lane-1?path=a.ts", laneRoute("r1", "lane-1", "diff", "a.ts")],
    ["#/repositories/r1/lanes/lane-1/other/x", laneRoute("r1", "lane-1")]
  ])("parseRoute_should_keep_old_and_partial_route_%s_working", (hash, route) => {
    expect(parseRoute(hash)).toEqual(route);
  });

  it("parseRoute_should_fall_back_to_home_when_hash_is_unknown_or_empty", () => {
    expect(parseRoute("#/nope")).toEqual({ name: "home" });
    expect(parseRoute("")).toEqual({ name: "home" });
  });

  it("parseRoute_should_ignore_event_when_it_is_not_a_positive_sequence", () => {
    expect(parseRoute("#/sessions/a1?event=nope")).toEqual({ name: "session", id: "a1" });
    expect(parseRoute("#/agent/a1?event=0")).toEqual({ name: "session", id: "a1" });
    expect(parseRoute("#/repositories/r1/lanes/l1?event=-2")).toEqual(laneRoute("r1", "l1"));
  });

  it.each<[string, Route | null]>([
    ["", { name: "home" }],
    ["#/", { name: "home" }],
    ["#/home?filter=nope", { name: "home" }],
    ["#/cockpit", { name: "home" }],
    ["#/needs-you", { name: "home", filter: "needs-you" }],
    ["#/costs", { name: "home" }],
    ["#/optimization", { name: "home" }],
    ["#/limits", { name: "home" }],
    ["#/usage", { name: "home" }],
    ["#/usage/limits", { name: "home" }],
    ["#/home", null],
    ["#/home?filter=needs-you", null],
    ["#/tasks", null],
    ["#/tasks/trash", null],
    ["#/repositories/r1", null],
    ["#/repositories/r1/overlap?overlap=shared", null],
    ["#/repositories/r1/overlap?overlap=overview", { name: "repositories", repositoryId: "r1", tab: "overlap" }],
    ["#/repositories/r1/overlap?overlap=nope", { name: "repositories", repositoryId: "r1", tab: "overlap" }],
    ["#/repositories/r1/tasks?overlap=files", { name: "repositories", repositoryId: "r1", tab: "tasks" }],
    ["#/repositories/r1/usage?overlap=files", { name: "repositories", repositoryId: "r1", tab: "usage" }],
    ["#/repositories/r1/lanes/lane-1?run=agent-1&event=3", null],
    ["#/repositories/r1/lanes/lane-1?view=diff&path=src%2Fa.ts", null],
    ["#/sessions/a1", null],
    ["#/agent/a1", { name: "session", id: "a1" }],
    ["#/agents", { name: "repositories", repositoryId: null }],
    ["#/radar", { name: "repositories", repositoryId: null }],
    ["#/radar/r1", { name: "repositories", repositoryId: "r1" }],
    ["#/foo", { name: "home" }],
    ["#/tasks/%E0%A4%A", { name: "home" }],
    ["#/repositories/r1/lanes/lane-1?path=a.ts", laneRoute("r1", "lane-1", "diff", "a.ts")]
  ])("redirectTarget_should_normalise_%s", (hash, route) => {
    expect(redirectTarget(hash)).toEqual(route);
  });

  it.each<[string, boolean]>([
    ["#/usage", true],
    ["#/usage/spend", true],
    ["#/usage/limits?x=1", true],
    ["#/costs", true],
    ["#/optimization", true],
    ["#/limits", true],
    ["#/home", false],
    ["#/repositories/usage", false],
    ["", false]
  ])("isLimitsLink_should_detect_%s", (hash, expected) => {
    expect(isLimitsLink(hash)).toBe(expected);
  });

  it("safeDecode_should_return_raw_segment_when_malformed", () => {
    expect(safeDecode("a%20b")).toBe("a b");
    expect(safeDecode("%E0%A4%A")).toBe("%E0%A4%A");
  });

  it("parseRoute_should_fall_back_to_home_on_malformed_hash", () => {
    expect(parseRoute("#/tasks/%E0%A4%A")).toEqual({ name: "home" });
  });

  it("isRepositoriesRoute_should_include_session_redirects", () => {
    expect(isRepositoriesRoute({ name: "session", id: "a1" })).toBe(true);
    expect(isRepositoriesRoute(laneRoute("r1", "l1"))).toBe(true);
    expect(isRepositoriesRoute({ name: "repositories", repositoryId: "r1", tab: "settings" })).toBe(true);
    expect(isRepositoriesRoute({ name: "home" })).toBe(false);
    expect(isRepositoriesRoute({ name: "task", taskId: "t1" })).toBe(false);
  });
});
