import { describe, expect, it } from "vitest";
import { session } from "../../test/fixtures";
import { filterAgents } from "./filterAgents";

describe("filterAgents", () => {
  const sessions = [
    session({ id: "old", status: "Idle", updatedAt: "2026-11-23T09:00:00Z", title: "Fix tests", cwd: "/lanes/repo/tests" }),
    session({ id: "observed", kind: "Observed", status: "Stopped", updatedAt: "2026-11-23T11:00:00Z", title: "Terminal", cwd: "/work/chatly" }),
    session({ id: "running", status: "Running", updatedAt: "2026-11-23T08:00:00Z", title: "Refactor login" })
  ];

  it("filterAgents_should_put_running_first_then_newest_when_no_filter_is_set", () => {
    expect(filterAgents(sessions, "all", "").map((item) => item.id)).toEqual(["running", "observed", "old"]);
  });

  it("filterAgents_should_keep_only_kind_when_kind_filter_is_set", () => {
    expect(filterAgents(sessions, "observed", "").map((item) => item.id)).toEqual(["observed"]);
  });

  it("filterAgents_should_match_title_case_insensitively_when_query_is_set", () => {
    expect(filterAgents(sessions, "all", "LOGIN").map((item) => item.id)).toEqual(["running"]);
  });
});
