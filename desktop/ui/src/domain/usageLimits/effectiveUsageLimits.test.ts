import { describe, expect, it } from "vitest";
import { effectiveSnapshot, effectiveWindow, isAwaitingRefresh, isLimitReachedNow, nextResetAt, observedAt } from "./effectiveUsageLimits";
import { limitWindow, limitsSnapshot } from "./usageLimitFixtures";

const now = Date.parse("2026-12-07T10:00:00Z");
const session = limitWindow({ usedPercent: 100, resetsAt: "2026-12-07T10:05:00Z", status: "Current", observedAt: "2026-12-07T09:58:00Z" });
const weekly = limitWindow({ id: "weekly", kind: "Weekly", label: "Weekly", usedPercent: 36, resetsAt: "2026-12-10T08:00:00Z", status: "Current", observedAt: "2026-12-07T09:58:00Z" });

describe("effectiveUsageLimits", () => {
  it("effectiveWindow_should_reset_a_window_whose_reset_passed", () => {
    expect(effectiveWindow(session, Date.parse("2026-12-07T10:05:00Z"))).toMatchObject({ usedPercent: 0, resetsAt: null, status: "Reset" });
  });

  it("effectiveWindow_should_mark_an_old_observation_stale", () => {
    expect(effectiveWindow(weekly, Date.parse("2026-12-07T10:14:00Z")).status).toBe("Stale");
    expect(effectiveWindow(weekly, now)).toMatchObject({ usedPercent: 36, status: "Current" });
  });

  it("effectiveWindow_should_keep_the_status_the_host_sent", () => {
    expect(effectiveWindow({ ...weekly, status: "Stale" }, now).status).toBe("Stale");
    expect(effectiveWindow(limitWindow({ status: "Reset", usedPercent: 0, resetsAt: null }), now).status).toBe("Reset");
  });

  it("effectiveSnapshot_should_clear_a_limit_whose_window_reset", () => {
    const snapshot = effectiveSnapshot(limitsSnapshot({ limitReached: true, windows: [session, weekly] }), Date.parse("2026-12-07T10:06:00Z"));

    expect(snapshot.limitReached).toBe(false);
    expect(snapshot.state).toBe("Stale");
    expect(isAwaitingRefresh(snapshot)).toBe(true);
    expect(isLimitReachedNow(snapshot)).toBe(false);
  });

  it("effectiveSnapshot_should_keep_a_limit_another_exhausted_window_still_holds", () => {
    const snapshot = effectiveSnapshot(limitsSnapshot({ limitReached: true, windows: [session, { ...weekly, usedPercent: 100 }] }), Date.parse("2026-12-07T10:06:00Z"));

    expect(snapshot.limitReached).toBe(true);
    expect(isLimitReachedNow(snapshot)).toBe(false);
  });

  it("effectiveSnapshot_should_report_a_current_limit_before_the_reset", () => {
    const snapshot = effectiveSnapshot(limitsSnapshot({ limitReached: true, windows: [session, weekly] }), now);

    expect(isLimitReachedNow(snapshot)).toBe(true);
    expect(effectiveSnapshot(snapshot, now)).toEqual(snapshot);
  });

  it("observedAt_should_name_the_oldest_stale_observation", () => {
    const snapshot = limitsSnapshot({ windows: [{ ...session, status: "Stale", observedAt: "2026-12-07T09:30:00Z" }, { ...weekly, status: "Stale", observedAt: "2026-12-07T09:20:00Z" }] });

    expect(observedAt(snapshot)).toBe("2026-12-07T09:20:00Z");
    expect(observedAt(limitsSnapshot())).toBe("2026-12-07T09:56:00Z");
  });

  it("nextResetAt_should_pick_the_earliest_future_reset", () => {
    const snapshots = [limitsSnapshot({ windows: [session, weekly] }), limitsSnapshot({ windows: [limitWindow({ resetsAt: "2026-12-07T09:00:00Z" })] })];

    expect(nextResetAt(snapshots, now)).toBe(Date.parse("2026-12-07T10:05:00Z"));
    expect(nextResetAt([], now)).toBeNull();
  });
});
