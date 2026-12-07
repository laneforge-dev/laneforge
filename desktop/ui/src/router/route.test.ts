import { describe, expect, it } from "vitest";
import { formatRoute, parseRoute, type Route } from "./route";

describe("route", () => {
  it.each<Route>([
    { name: "cockpit" },
    { name: "optimization" },
    { name: "limits" },
    { name: "radar", repositoryId: null },
    { name: "agents" },
    { name: "agent", id: "a1" },
    { name: "agent", id: "a1", event: 42 },
    { name: "radar", repositoryId: "r1" },
    { name: "diff", repositoryId: "r1", laneId: "branch:lf/x", path: "src/a b.ts" },
    { name: "diff", repositoryId: "r1", laneId: "worktree:/tmp/w", path: null },
    { name: "revision", repositoryId: "r1", laneId: "branch:lf/x", kind: "commit", sha: "a".repeat(40), path: "src/a b.ts" },
    { name: "revision", repositoryId: "r1", laneId: "branch:lf/x", kind: "stash", sha: "b".repeat(40), path: null },
    { name: "settings" }
  ])("formatRoute_should_round_trip_%o", (route) => {
    expect(parseRoute(formatRoute(route))).toEqual(route);
  });

  it("parseRoute_should_fall_back_to_cockpit_when_hash_is_unknown_or_empty", () => {
    expect(parseRoute("#/nope")).toEqual({ name: "cockpit" });
    expect(parseRoute("")).toEqual({ name: "cockpit" });
  });

  it("parseRoute_should_ignore_event_when_it_is_not_a_positive_sequence", () => {
    expect(parseRoute("#/agent/a1?event=nope")).toEqual({ name: "agent", id: "a1" });
    expect(parseRoute("#/agent/a1?event=0")).toEqual({ name: "agent", id: "a1" });
  });

  it("parseRoute_should_fall_back_to_agents_when_id_is_missing", () => {
    expect(parseRoute("#/agent")).toEqual({ name: "agents" });
  });
});
