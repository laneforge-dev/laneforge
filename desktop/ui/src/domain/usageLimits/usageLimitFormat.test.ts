import { describe, expect, it } from "vitest";
import {
  compactLabel,
  compactSummary,
  creditsLabel,
  formatClockTime,
  formatResetAbsolute,
  formatResetRelative,
  planLabel,
  severityFor,
  tightestWindow,
  updatedLabel,
  usageSummary,
  usedPercent
} from "./usageLimitFormat";
import { displayText } from "../../test/fixtures";
import { limitWindow, limitsSnapshot } from "./usageLimitFixtures";

const now = Date.parse("2026-12-07T10:00:00Z");

describe("usageLimitFormat", () => {
  it("usedPercent_should_clamp_between_0_and_100", () => {
    expect(usedPercent(limitWindow({ usedPercent: 130 }))).toBe(100);
    expect(usedPercent(limitWindow({ usedPercent: 36.4 }))).toBe(36);
    expect(usedPercent(limitWindow({ usedPercent: -5 }))).toBe(0);
  });

  it.each([
    [74, "neutral"],
    [75, "warning"],
    [89, "warning"],
    [90, "danger"],
    [100, "danger"]
  ] as const)("severityFor_%i_used_should_be_%s", (used, expected) => {
    expect(severityFor(used)).toBe(expected);
  });

  it("compactLabel_should_derive_session_hours_and_week", () => {
    expect(compactLabel(limitWindow({ windowMinutes: 300 }))).toBe("5h");
    expect(compactLabel(limitWindow({ windowMinutes: 90 }))).toBe("90m");
    expect(compactLabel(limitWindow({ windowMinutes: null }))).toBe("Session");
    expect(compactLabel(limitWindow({ kind: "Weekly", label: "Weekly" }))).toBe("Week");
  });

  it("compactSummary_should_skip_model_and_other_windows_and_mark_stale_data", () => {
    const windows = [
      limitWindow(),
      limitWindow({ id: "weekly", kind: "Weekly", label: "Weekly", usedPercent: 40 }),
      limitWindow({ id: "fable", kind: "WeeklyModel", label: "Weekly · Fable", usedPercent: 90 }),
      limitWindow({ id: "spend", kind: "Other", label: "Spend limit", usedPercent: 10 })
    ];

    expect(compactSummary(limitsSnapshot({ windows }), now)).toBe("5h 36% used · Week 40% used");
    expect(compactSummary(limitsSnapshot({ windows, state: "Stale", fetchedAt: "2026-12-07T09:40:00Z" }), now)).toBe(
      `5h 36% used · Week 40% used · as of ${formatClockTime("2026-12-07T09:40:00Z")}`
    );
    expect(compactSummary(limitsSnapshot({ windows: [] }), now)).toBeNull();
  });

  it("tightestWindow_should_pick_the_highest_usage", () => {
    const weekly = limitWindow({ id: "weekly", kind: "Weekly", usedPercent: 80 });
    expect(tightestWindow([limitWindow(), weekly])).toBe(weekly);
    expect(tightestWindow([])).toBeNull();
  });

  it("formatResetRelative_should_show_hours_and_minutes", () => {
    expect(formatResetRelative("2026-12-07T12:10:00Z", now)).toBe("resets in 2 h 10 min");
    expect(formatResetRelative("2026-12-07T10:45:00Z", now)).toBe("resets in 45 min");
    expect(formatResetRelative("2026-12-07T13:00:00Z", now)).toBe("resets in 3 h");
    expect(formatResetRelative("2026-12-10T14:00:00Z", now)).toBe("resets in 3 d 4 h");
    expect(formatResetRelative("2026-12-07T09:00:00Z", now)).toBe("resets now");
  });

  it("formatResetAbsolute_should_use_the_given_time_zone", () => {
    expect(formatResetAbsolute("2026-12-07T12:10:00Z", "Europe/Berlin")).toBe("Mon, Dec 7, 1:10 PM");
    expect(formatResetAbsolute("2026-12-07T12:10:00Z", "America/New_York")).toBe("Mon, Dec 7, 7:10 AM");
  });

  it("labels_should_format_plan_credits_and_update_time", () => {
    expect(planLabel("plus")).toBe("Plus");
    expect(planLabel("max_5x")).toBe("Max 5x");
    expect(planLabel("max_20x")).toBe("Max 20x");
    expect(planLabel("max")).toBe("Max");
    expect(planLabel("api_key")).toBe("API key");
    expect(planLabel(null)).toBeNull();
    expect(creditsLabel({ hasCredits: true, unlimited: false, balance: "12.50" })).toBe("Credits: 12.50");
    expect(creditsLabel({ hasCredits: true, unlimited: true, balance: null })).toBe("Unlimited credits");
    expect(creditsLabel({ hasCredits: false, unlimited: false, balance: null })).toBe("No credits");
    expect(updatedLabel(limitsSnapshot(), now)).toBe("Updated 4 min ago");
    expect(updatedLabel(limitsSnapshot({ fetchedAt: null }), now)).toBe("Not read yet");
  });

  it("usageSummary_should_describe_limits_or_fall_back_to_the_message", () => {
    expect(usageSummary(limitsSnapshot(), now)).toBe("Claude limits: 5h 36% used · Week 40% used · Week resets in 2 d 22 h");
    expect(usageSummary(limitsSnapshot({ limitReached: true }), now)).toContain("Limit reached · ");
    expect(usageSummary(limitsSnapshot({ state: "SignedOut", windows: [], message: displayText("Sign in to Claude.") }), now)).toBe(
      "Sign in to Claude."
    );
    expect(usageSummary(null, now)).toBe("Usage limits are not available yet.");
  });
});
