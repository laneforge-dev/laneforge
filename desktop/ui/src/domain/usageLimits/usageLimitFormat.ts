import { agentLabel } from "../agentCatalog/agentCatalogStore";
import type { UsageLimitCredits, UsageLimitState, UsageLimitWindow, UsageLimitsSnapshot } from "../../api/types/usageLimits";
import { effectiveSnapshot, isAwaitingRefresh, isLimitReachedNow, observedAt } from "./effectiveUsageLimits";
import { dateTimeFormat, displayTextToString, t, type MessageKey } from "@/i18n";

type UsageLimitSeverity = "neutral" | "warning" | "danger";

export const severityTextClass: Record<UsageLimitSeverity, string> = {
  neutral: "",
  warning: "text-warn",
  danger: "font-bold text-warn"
};

export const severityBarClass: Record<UsageLimitSeverity, string> = {
  neutral: "bg-brand",
  warning: "bg-warn/60",
  danger: "bg-warn"
};

export function usedPercent(window: UsageLimitWindow): number {
  return Math.round(Math.min(100, Math.max(0, window.usedPercent)));
}

export function severityFor(used: number): UsageLimitSeverity {
  if (used >= 90) {
    return "danger";
  }

  return used >= 75 ? "warning" : "neutral";
}

export function stateLabel(state: UsageLimitState): string {
  return t(`usageLimits.state.${state}`);
}

function providerName(snapshot: UsageLimitsSnapshot): string {
  return agentLabel(snapshot.agentId);
}

const planKeys: Record<string, MessageKey> = {
  max_5x: "usageLimits.plan.max5x",
  max_20x: "usageLimits.plan.max20x",
  api_key: "usageLimits.plan.apiKey"
};

export function planLabel(plan: string | null): string | null {
  const trimmed = plan?.trim();
  if (!trimmed) {
    return null;
  }

  const key = planKeys[trimmed];
  return key ? t(key) : trimmed.charAt(0).toUpperCase() + trimmed.slice(1);
}

export function creditsLabel(credits: UsageLimitCredits): string {
  if (credits.unlimited) {
    return t("usageLimits.credits.unlimited");
  }

  if (!credits.hasCredits) {
    return t("usageLimits.credits.none");
  }

  return credits.balance ? t("usageLimits.credits.balance", { balance: credits.balance }) : t("usageLimits.credits.available");
}

export function compactLabel(window: UsageLimitWindow): string {
  switch (window.kind) {
    case "Session": {
      const minutes = window.windowMinutes;
      if (!minutes) {
        return t("usageLimits.compact.session");
      }

      return minutes % 60 === 0 ? t("usageLimits.compact.hours", { hours: minutes / 60 }) : t("usageLimits.compact.minutes", { minutes });
    }
    case "Weekly":
      return t("usageLimits.compact.week");
    default:
      return window.label;
  }
}

export function compactWindows(snapshot: UsageLimitsSnapshot): UsageLimitWindow[] {
  return snapshot.windows.filter((window) => window.kind === "Session" || window.kind === "Weekly");
}

export function tightestWindow(windows: UsageLimitWindow[]): UsageLimitWindow | null {
  return windows.reduce<UsageLimitWindow | null>(
    (tightest, window) => (!tightest || usedPercent(window) > usedPercent(tightest) ? window : tightest),
    null
  );
}

const clockTimeOptions: Intl.DateTimeFormatOptions = { hour: "numeric", minute: "2-digit" };

export function formatClockTime(iso: string, timeZone?: string): string {
  return dateTimeFormat(timeZone ? { ...clockTimeOptions, timeZone } : clockTimeOptions).format(new Date(iso));
}

function asOfLabel(snapshot: UsageLimitsSnapshot): string {
  const observed = observedAt(snapshot);
  return snapshot.state === "Stale" && !isAwaitingRefresh(snapshot) && observed ? t("usageLimits.asOf", { time: formatClockTime(observed) }) : "";
}

export function freshnessLabel(snapshot: UsageLimitsSnapshot): string {
  return isAwaitingRefresh(snapshot) ? t("usageLimits.resetRefreshing") : asOfLabel(snapshot);
}

function staleSuffix(snapshot: UsageLimitsSnapshot): string {
  const label = freshnessLabel(snapshot);
  return label ? t("usageLimits.summary.stale", { age: label }) : "";
}

export function compactSummary(raw: UsageLimitsSnapshot, now: number): string | null {
  const snapshot = effectiveSnapshot(raw, now);
  const windows = compactWindows(snapshot);
  if (windows.length === 0) {
    return null;
  }

  return (
    windows
      .map((window) => t("usageLimits.compact.used", { label: compactLabel(window), percent: usedPercent(window) }))
      .join(t("usageLimits.summary.join")) + staleSuffix(snapshot)
  );
}

export function formatDuration(minutes: number): string {
  if (minutes < 60) {
    return t("usageLimits.duration.minutes", { minutes });
  }

  if (minutes < 1440) {
    const hours = Math.floor(minutes / 60);
    const rest = minutes % 60;
    return rest > 0 ? t("usageLimits.duration.hoursMinutes", { hours, minutes: rest }) : t("usageLimits.duration.hours", { hours });
  }

  const days = Math.floor(minutes / 1440);
  const hours = Math.floor((minutes % 1440) / 60);
  return hours > 0 ? t("usageLimits.duration.daysHours", { days, hours }) : t("usageLimits.duration.days", { days });
}

export function formatResetRelative(resetsAt: string, now: number): string {
  const minutes = Math.ceil((Date.parse(resetsAt) - now) / 60_000);
  return minutes <= 0 ? t("usageLimits.reset.now") : t("usageLimits.reset.in", { duration: formatDuration(minutes) });
}

const resetAbsoluteOptions: Intl.DateTimeFormatOptions = {
  weekday: "short",
  month: "short",
  day: "numeric",
  hour: "numeric",
  minute: "2-digit"
};

export function formatResetAbsolute(resetsAt: string, timeZone?: string): string {
  return dateTimeFormat(timeZone ? { ...resetAbsoluteOptions, timeZone } : resetAbsoluteOptions).format(new Date(resetsAt));
}

function formatAge(iso: string, now: number): string {
  const minutes = Math.floor((now - Date.parse(iso)) / 60_000);
  if (minutes < 1) {
    return t("usageLimits.ago.justNow");
  }

  if (minutes < 60) {
    return t("usageLimits.ago.minutes", { minutes });
  }

  const hours = Math.floor(minutes / 60);
  return hours < 24 ? t("usageLimits.ago.hours", { hours }) : t("usageLimits.ago.days", { days: Math.floor(hours / 24) });
}

export function updatedLabel(snapshot: UsageLimitsSnapshot, now: number): string {
  return snapshot.fetchedAt ? t("usageLimits.updated", { age: formatAge(snapshot.fetchedAt, now) }) : t("usageLimits.notReadYet");
}

export function usageSummary(raw: UsageLimitsSnapshot | null, now: number): string {
  if (!raw) {
    return t("usageLimits.summary.unavailableYet");
  }

  const snapshot = effectiveSnapshot(raw, now);
  const summary = compactSummary(snapshot, now);
  if (!summary) {
    return snapshot.message ? displayTextToString(snapshot.message) : t("usageLimits.summary.providerUnavailable", { agent: providerName(snapshot) });
  }

  const tightest = tightestWindow(compactWindows(snapshot));
  const reset = tightest?.resetsAt
    ? t("usageLimits.summary.reset", { label: compactLabel(tightest), reset: formatResetRelative(tightest.resetsAt, now) })
    : "";
  const reached = isLimitReachedNow(snapshot) ? t("usageLimits.summary.reached") : "";
  return t("usageLimits.summary.line", { agent: providerName(snapshot), reached, summary, reset });
}

export function isAllowanceWindow(window: UsageLimitWindow): boolean {
  return window.kind === "ExtraUsage" || window.kind === "Spend";
}

export function windowScope(window: UsageLimitWindow): string | null {
  const scope = window.scope?.trim();
  return scope && !window.label.includes(scope) ? scope : null;
}
