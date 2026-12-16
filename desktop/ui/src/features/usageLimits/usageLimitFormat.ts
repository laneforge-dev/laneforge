import { agentLabel } from "../agentCatalog/agentCatalogStore";
import type { UsageLimitCredits, UsageLimitState, UsageLimitWindow, UsageLimitsSnapshot } from "../../api/types/usageLimits";
import { shortAge } from "../../lib/format";

export type UsageLimitSeverity = "neutral" | "warning" | "danger";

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

const stateLabels: Record<UsageLimitState, string> = {
  Available: "Available",
  Stale: "Stale",
  SignedOut: "Signed out",
  ApiKey: "API key",
  Unsupported: "Unsupported",
  Unavailable: "Unavailable",
  RateLimited: "Rate limited"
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
  return stateLabels[state];
}

export function providerName(snapshot: UsageLimitsSnapshot): string {
  return agentLabel(snapshot.agentId);
}

export function planLabel(plan: string | null): string | null {
  const trimmed = plan?.trim();
  return trimmed ? trimmed.charAt(0).toUpperCase() + trimmed.slice(1) : null;
}

export function creditsLabel(credits: UsageLimitCredits): string {
  if (credits.unlimited) {
    return "Unlimited credits";
  }

  if (!credits.hasCredits) {
    return "No credits";
  }

  return credits.balance ? `Credits: ${credits.balance}` : "Credits available";
}

export function compactLabel(window: UsageLimitWindow): string {
  switch (window.kind) {
    case "Session": {
      const minutes = window.windowMinutes;
      if (!minutes) {
        return "Session";
      }

      return minutes % 60 === 0 ? `${minutes / 60}h` : `${minutes}m`;
    }
    case "Weekly":
      return "Week";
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

export function compactText(window: UsageLimitWindow): string {
  return `${compactLabel(window)} ${usedPercent(window)}%`;
}

export function staleAge(snapshot: UsageLimitsSnapshot, now: number): string {
  return snapshot.state === "Stale" && snapshot.fetchedAt ? `${shortAge(snapshot.fetchedAt, now)} ago` : "";
}

export function staleSuffix(snapshot: UsageLimitsSnapshot, now: number): string {
  const age = staleAge(snapshot, now);
  return age ? ` · ${age}` : "";
}

export function compactSummary(snapshot: UsageLimitsSnapshot, now: number): string | null {
  const windows = compactWindows(snapshot);
  if (windows.length === 0) {
    return null;
  }

  return windows.map((window) => `${compactText(window)} used`).join(" · ") + staleSuffix(snapshot, now);
}

export function formatDuration(minutes: number): string {
  if (minutes < 60) {
    return `${minutes} min`;
  }

  if (minutes < 1440) {
    const hours = Math.floor(minutes / 60);
    const rest = minutes % 60;
    return rest > 0 ? `${hours} h ${rest} min` : `${hours} h`;
  }

  const days = Math.floor(minutes / 1440);
  const hours = Math.floor((minutes % 1440) / 60);
  return hours > 0 ? `${days} d ${hours} h` : `${days} d`;
}

export function formatResetRelative(resetsAt: string, now: number): string {
  const minutes = Math.ceil((Date.parse(resetsAt) - now) / 60_000);
  return minutes <= 0 ? "resets now" : `resets in ${formatDuration(minutes)}`;
}

export function formatResetAbsolute(resetsAt: string, timeZone?: string): string {
  return new Intl.DateTimeFormat("en-US", {
    weekday: "short",
    month: "short",
    day: "numeric",
    hour: "numeric",
    minute: "2-digit",
    timeZone
  }).format(new Date(resetsAt));
}

export function formatAge(iso: string, now: number): string {
  const minutes = Math.floor((now - Date.parse(iso)) / 60_000);
  if (minutes < 1) {
    return "just now";
  }

  if (minutes < 60) {
    return `${minutes} min ago`;
  }

  const hours = Math.floor(minutes / 60);
  return hours < 24 ? `${hours} h ago` : `${Math.floor(hours / 24)} d ago`;
}

export function updatedLabel(snapshot: UsageLimitsSnapshot, now: number): string {
  return snapshot.fetchedAt ? `Updated ${formatAge(snapshot.fetchedAt, now)}` : "Not read yet";
}

export function usageSummary(snapshot: UsageLimitsSnapshot | null, now: number): string {
  if (!snapshot) {
    return "Usage limits are not available yet.";
  }

  const summary = compactSummary(snapshot, now);
  if (!summary) {
    return snapshot.message?.text ?? `${providerName(snapshot)} limits are not available.`;
  }

  const tightest = tightestWindow(compactWindows(snapshot));
  const reset = tightest?.resetsAt ? ` · ${compactLabel(tightest)} ${formatResetRelative(tightest.resetsAt, now)}` : "";
  const reached = snapshot.limitReached ? "Limit reached · " : "";
  return `${providerName(snapshot)} limits: ${reached}${summary}${reset}`;
}
