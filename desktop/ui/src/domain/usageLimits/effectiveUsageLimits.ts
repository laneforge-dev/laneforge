import type { UsageLimitWindow, UsageLimitsSnapshot } from "../../api/types/usageLimits";

const staleAfterMs = 15 * 60_000;

const maxTimerDelayMs = 2_147_000_000;

function isExhausted(window: UsageLimitWindow): boolean {
  return window.usedPercent >= 100;
}

function hasResetBy(window: UsageLimitWindow, now: number): boolean {
  return window.resetsAt !== null && Date.parse(window.resetsAt) <= now;
}

export function effectiveWindow(window: UsageLimitWindow, now: number): UsageLimitWindow {
  if (hasResetBy(window, now)) {
    return { ...window, usedPercent: 0, resetsAt: null, status: "Reset" };
  }

  if (window.status === "Reset") {
    return window;
  }

  const observedAt = window.observedAt ? Date.parse(window.observedAt) : null;
  const stale = window.status === "Stale" || (observedAt !== null && now - observedAt > staleAfterMs);
  return { ...window, status: stale ? "Stale" : "Current" };
}

export function effectiveSnapshot(snapshot: UsageLimitsSnapshot, now: number): UsageLimitsSnapshot {
  const windows = snapshot.windows.map((window) => effectiveWindow(window, now));
  const ended = snapshot.windows.filter((window, index) => windows[index].status === "Reset" && window.status !== "Reset");
  const remaining = snapshot.windows.filter((_, index) => windows[index].status !== "Reset");
  const limitReached = snapshot.limitReached && (!ended.some(isExhausted) || remaining.some(isExhausted));
  const outdated = windows.some((window) => window.status !== "Current");
  return {
    ...snapshot,
    windows,
    limitReached,
    state: snapshot.state === "Available" && outdated ? "Stale" : snapshot.state
  };
}

export function isWindowCurrent(window: UsageLimitWindow): boolean {
  return (window.status ?? "Current") === "Current";
}

export function isLimitReachedNow(snapshot: UsageLimitsSnapshot): boolean {
  return snapshot.limitReached && snapshot.state === "Available";
}

export function isAwaitingRefresh(snapshot: UsageLimitsSnapshot): boolean {
  return snapshot.windows.some((window) => window.status === "Reset");
}

export function observedAt(snapshot: UsageLimitsSnapshot): string | null {
  const observed = snapshot.windows
    .filter((window) => window.status === "Stale" && window.observedAt)
    .map((window) => window.observedAt as string)
    .sort((left, right) => Date.parse(left) - Date.parse(right));
  return observed[0] ?? snapshot.fetchedAt;
}

export function nextResetAt(snapshots: readonly UsageLimitsSnapshot[], now: number): number | null {
  let next: number | null = null;
  for (const snapshot of snapshots) {
    for (const window of snapshot.windows) {
      const resetsAt = window.resetsAt ? Date.parse(window.resetsAt) : Number.NaN;
      if (resetsAt > now && (next === null || resetsAt < next)) {
        next = resetsAt;
      }
    }
  }

  return next !== null && next - now <= maxTimerDelayMs ? next : null;
}
