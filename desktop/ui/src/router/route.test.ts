import { describe, expect, it } from "vitest";
import { formatRoute, isRepositoriesRoute, laneRoute, parseRoute, type Route } from "./route";

const sha = "a".repeat(40);

describe("route", () => {
  it.each<Route>([
    { name: "cockpit" },
    { name: "needs-you" },
    { name: "optimization" },
    { name: "limits" },
    { name: "costs" },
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
    { name: "settings" }
  ])("formatRoute_should_round_trip_%o", (route) => {
    expect(parseRoute(formatRoute(route))).toEqual(route);
  });

  it.each<[Route, string]>([
    [{ name: "session", id: "a1" }, "#/sessions/a1"],
    [{ name: "repositories", repositoryId: null }, "#/repositories"],
    [{ name: "repositories", repositoryId: "r1" }, "#/repositories/r1"],
    [laneRoute("r1", "lane-1"), "#/repositories/r1/lanes/lane-1"],
    [{ ...laneRoute("r1", "lane-1"), event: 3 }, "#/repositories/r1/lanes/lane-1?event=3"],
    [{ ...laneRoute("r1", "lane-1"), run: "agent-1", event: 3 }, "#/repositories/r1/lanes/lane-1?run=agent-1&event=3"],
    [laneRoute("r1", "lane-1", "diff"), "#/repositories/r1/lanes/lane-1?view=diff"],
    [laneRoute("r1", "lane-1", "diff", "a.ts"), "#/repositories/r1/lanes/lane-1?view=diff&path=a.ts"],
    [{ name: "revision", repositoryId: "r1", laneId: "lane-1", kind: "commit", sha, path: null }, `#/repositories/r1/lanes/lane-1/commit/${sha}`]
  ])("formatRoute_should_use_the_lane_paths_%o", (route, hash) => {
    expect(formatRoute(route)).toBe(hash);
  });

  it.each<[string, Route]>([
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

  it("parseRoute_should_fall_back_to_cockpit_when_hash_is_unknown_or_empty", () => {
    expect(parseRoute("#/nope")).toEqual({ name: "cockpit" });
    expect(parseRoute("")).toEqual({ name: "cockpit" });
  });

  it("parseRoute_should_ignore_event_when_it_is_not_a_positive_sequence", () => {
    expect(parseRoute("#/sessions/a1?event=nope")).toEqual({ name: "session", id: "a1" });
    expect(parseRoute("#/agent/a1?event=0")).toEqual({ name: "session", id: "a1" });
    expect(parseRoute("#/repositories/r1/lanes/l1?event=-2")).toEqual(laneRoute("r1", "l1"));
  });

  it("isRepositoriesRoute_should_include_session_redirects", () => {
    expect(isRepositoriesRoute({ name: "session", id: "a1" })).toBe(true);
    expect(isRepositoriesRoute(laneRoute("r1", "l1"))).toBe(true);
    expect(isRepositoriesRoute({ name: "cockpit" })).toBe(false);
  });
});
