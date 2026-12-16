import { describe, expect, it } from "vitest";
import { event } from "../../test/fixtures";
import { formatCost, isMostlyEstimated } from "../../lib/format";
import { costSummary } from "./costFixtures";
import { costQuery, localDay, periodDays } from "./costPeriods";
import { budgetShare, cacheShare, contextShare, dayBars, latestUsage, worstBudget } from "./costStats";

const usage = {
  model: "claude-sonnet-5-5",
  inputTokens: 10,
  cachedInputTokens: 0,
  cacheWriteTokens: 0,
  outputTokens: 5,
  reasoningTokens: 0,
  contextTokens: 150_000,
  contextWindow: 200_000,
  occurredAt: null
};

describe("costStats", () => {
  it("dayBars_should_fill_missing_days_with_zero", () => {
    const bars = dayBars(costSummary(), ["2026-11-23", "2026-11-24", "2026-11-25"]);

    expect(bars).toEqual([
      { day: "2026-11-23", costUsd: 0, estimatedUsd: 0 },
      { day: "2026-11-24", costUsd: 3, estimatedUsd: 1 },
      { day: "2026-11-25", costUsd: 1.5, estimatedUsd: 0.5 }
    ]);
  });

  it("cacheShare_should_divide_cached_by_all_tokens", () => {
    expect(cacheShare(costSummary())).toBeCloseTo(0.6);
    expect(cacheShare(costSummary({ tokens: 0, cachedInputTokens: 0 }))).toBe(0);
  });

  it("worstBudget_should_pick_over_before_warn", () => {
    const status = (period: "Day" | "Week" | "Month", state: "Under" | "Warn" | "Over") => ({
      period,
      state,
      limitUsd: 10,
      spentUsd: 5,
      projectedUsd: 8,
      periodStart: "",
      periodEnd: "",
      atLimit: "Warn" as const
    });

    expect(worstBudget([status("Day", "Warn"), status("Month", "Over"), status("Week", "Under")])?.period).toBe("Month");
    expect(worstBudget([])).toBeNull();
    expect(budgetShare({ ...status("Day", "Over"), spentUsd: 15 })).toBe(1);
  });

  it("latestUsage_should_return_last_event_with_context", () => {
    const events = [event(1, { kind: "Usage", usage }), event(2, { kind: "Usage", usage: { ...usage, contextTokens: null } })];

    expect(latestUsage(events)).toBe(usage);
    expect(contextShare(latestUsage(events))).toBe(0.75);
    expect(contextShare(null)).toBeNull();
  });

  it("periods_should_start_at_local_midnight", () => {
    const now = new Date(2026, 10, 25, 15, 30);

    expect(new Date(costQuery("today", now).from)).toEqual(new Date(2026, 10, 25));
    expect(new Date(costQuery("month", now).from)).toEqual(new Date(2026, 10, 1));
    expect(costQuery("today", now).tzOffset).toBe(-now.getTimezoneOffset());
    expect(periodDays("week", now)).toHaveLength(7);
    expect(periodDays("week", now).at(-1)).toBe(localDay(now));
  });

  it("formatCost_should_mark_estimates_and_keep_small_amounts_visible", () => {
    expect(formatCost(1.234, true)).toBe("≈$1.23");
    expect(formatCost(0.004)).toBe("$0.004");
    expect(formatCost(null, true)).toBe("—");
    expect(isMostlyEstimated(100, 0.5)).toBe(false);
    expect(isMostlyEstimated(100, 2)).toBe(true);
  });
});
