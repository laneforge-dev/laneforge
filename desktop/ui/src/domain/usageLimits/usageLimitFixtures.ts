import type { UsageLimitWindow, UsageLimitsSnapshot } from "../../api/types/usageLimits";

export function limitWindow(overrides: Partial<UsageLimitWindow> = {}): UsageLimitWindow {
  return {
    id: "session",
    kind: "Session",
    label: "5-hour window",
    scope: null,
    usedPercent: 36,
    resetsAt: "2026-12-07T12:10:00Z",
    windowMinutes: 300,
    ...overrides
  };
}

export function limitsSnapshot(overrides: Partial<UsageLimitsSnapshot> = {}): UsageLimitsSnapshot {
  return {
    agentId: "claude-code",
    state: "Available",
    plan: null,
    windows: [
      limitWindow(),
      limitWindow({ id: "weekly", kind: "Weekly", label: "Weekly", usedPercent: 40, resetsAt: "2026-12-10T08:00:00Z", windowMinutes: 10080 })
    ],
    credits: null,
    limitReached: false,
    fetchedAt: "2026-12-07T09:56:00Z",
    refreshedAt: "2026-12-07T09:56:00Z",
    message: null,
    ...overrides
  };
}
