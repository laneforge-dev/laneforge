import type { DisplayText } from "./common";

export type UsageLimitState = "Available" | "Stale" | "SignedOut" | "ApiKey" | "Unsupported" | "Unavailable" | "RateLimited";

export type UsageLimitWindowKind = "Session" | "Weekly" | "WeeklyModel" | "ExtraUsage" | "Spend" | "Other";

export type UsageLimitWindowStatus = "Current" | "Stale" | "Reset";

export type UsageLimitSource = "Session" | "Probe";

export interface UsageLimitWindow {
  id: string;
  kind: UsageLimitWindowKind;
  label: string;
  scope: string | null;
  usedPercent: number;
  resetsAt: string | null;
  windowMinutes: number | null;
  status?: UsageLimitWindowStatus;
  observedAt?: string | null;
  source?: UsageLimitSource | null;
}

export interface UsageLimitCredits {
  hasCredits: boolean;
  unlimited: boolean;
  balance: string | null;
}

export interface UsageLimitsSnapshot {
  agentId: string;
  state: UsageLimitState;
  plan: string | null;
  windows: UsageLimitWindow[];
  credits: UsageLimitCredits | null;
  limitReached: boolean;
  fetchedAt: string | null;
  refreshedAt: string | null;
  message: DisplayText | null;
}

export interface GetUsageLimitsResponse {
  agents: UsageLimitsSnapshot[];
}

export interface UsageLimitsUpdated {
  snapshot: UsageLimitsSnapshot;
}
