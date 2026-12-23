import { describe, expect, it } from "vitest";
import type { LaneTokens } from "../../api/types/laneTokens";
import { allAgents, usageRangeStart, usageRows, usageShareLabel, usageTotals } from "./repositoryUsage";
import { limitWindow, limitsSnapshot } from "./usageLimitFixtures";

const now = Date.parse("2026-12-07T10:00:30Z");

function lane(overrides: Partial<LaneTokens> = {}): LaneTokens {
  return {
    laneId: "lane-1",
    repositoryId: "repo-1",
    repositoryName: "api",
    laneName: "Checkout",
    branch: null,
    kind: "Branch",
    removed: false,
    agentId: "claude-code",
    tokens: 100,
    costUsd: null,
    costEstimated: false,
    ...overrides
  };
}

function response(lanes: LaneTokens[]) {
  return { from: "", to: "", totalTokens: lanes.reduce((sum, entry) => sum + entry.tokens, 0), lanes };
}

describe("usageRangeStart", () => {
  const claude = limitsSnapshot();
  const codex = limitsSnapshot({
    agentId: "codex",
    windows: [
      limitWindow({ resetsAt: "2026-12-07T11:00:00Z" }),
      limitWindow({ id: "weekly", kind: "Weekly", label: "Weekly", resetsAt: "2026-12-09T08:00:00Z", windowMinutes: 10080 })
    ]
  });

  it("uses_the_selected_agents_five_hour_window", () => {
    expect(usageRangeStart("session", [claude, codex], "claude-code", now)).toBe("2026-12-07T07:10:00.000Z");
    expect(usageRangeStart("session", [claude, codex], "codex", now)).toBe("2026-12-07T06:00:00.000Z");
  });

  it("uses_the_earliest_window_start_for_all_agents", () => {
    expect(usageRangeStart("session", [claude, codex], allAgents, now)).toBe("2026-12-07T06:00:00.000Z");
    expect(usageRangeStart("week", [claude, codex], allAgents, now)).toBe("2026-12-02T08:00:00.000Z");
  });

  it("falls_back_to_a_rolling_window_without_a_snapshot", () => {
    expect(usageRangeStart("session", [], allAgents, now)).toBe("2026-12-07T05:00:00.000Z");
    expect(usageRangeStart("session", [claude], "codex", now)).toBe("2026-12-07T05:00:00.000Z");
    expect(usageRangeStart("week", [limitsSnapshot({ windows: [limitWindow()] })], "claude-code", now)).toBe("2026-11-30T10:00:00.000Z");
  });

  it("uses_the_agents_weekly_window_for_the_week", () => {
    expect(usageRangeStart("week", [claude], "claude-code", now)).toBe("2026-12-03T08:00:00.000Z");
  });

  it("goes_back_thirty_days_for_the_month", () => {
    expect(usageRangeStart("month", [claude], "claude-code", now)).toBe("2026-11-07T10:00:00.000Z");
  });
});

describe("usageRows", () => {
  it("sorts_by_tokens_and_shares_the_total_of_the_rows_shown", () => {
    const rows = usageRows(response([lane({ laneId: "a", tokens: 100 }), lane({ laneId: "b", tokens: 300 }), lane({ laneId: "b", agentId: "codex", tokens: 100 })]));

    expect(rows.map((row) => [row.key, row.percent])).toEqual([
      ["b|claude-code", 60],
      ["a|claude-code", 20],
      ["b|codex", 20]
    ]);
  });

  it("is_empty_without_a_response", () => {
    expect(usageRows(null)).toEqual([]);
  });
});

describe("usageTotals", () => {
  it("sums_known_costs_and_keeps_the_estimate_flag", () => {
    const rows = usageRows(response([lane({ laneId: "a", costUsd: 0.25 }), lane({ laneId: "b", costUsd: 0.125, costEstimated: true }), lane({ laneId: "c" })]));

    expect(usageTotals(rows)).toEqual({ tokens: 300, costUsd: 0.375, costEstimated: true });
  });

  it("has_no_cost_when_no_row_has_one", () => {
    expect(usageTotals(usageRows(response([lane()]))).costUsd).toBeNull();
  });
});

describe("usageShareLabel", () => {
  it("rounds_and_marks_tiny_shares", () => {
    expect(usageShareLabel(42.4)).toBe("42%");
    expect(usageShareLabel(0.4)).toBe("<1%");
  });
});
