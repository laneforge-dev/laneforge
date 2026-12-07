import type { AgentVendor } from "./agents";

export type UsageLimitState = "Available" | "Stale" | "SignedOut" | "ApiKey" | "Unsupported" | "Unavailable" | "RateLimited";

export type UsageLimitWindowKind = "Session" | "Weekly" | "WeeklyModel" | "Other";

export interface UsageLimitWindow {
  id: string;
  kind: UsageLimitWindowKind;
  label: string;
  usedPercent: number;
  resetsAt: string | null;
  windowMinutes: number | null;
}

export interface UsageLimitCredits {
  hasCredits: boolean;
  unlimited: boolean;
  balance: string | null;
}

export interface UsageLimitsSnapshot {
  provider: AgentVendor;
  state: UsageLimitState;
  plan: string | null;
  windows: UsageLimitWindow[];
  credits: UsageLimitCredits | null;
  limitReached: boolean;
  fetchedAt: string | null;
  refreshedAt: string | null;
  message: string | null;
}

export interface GetUsageLimitsResponse {
  providers: UsageLimitsSnapshot[];
}
