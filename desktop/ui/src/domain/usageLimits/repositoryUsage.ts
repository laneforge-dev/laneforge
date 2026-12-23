import type { GetLaneTokensResponse, LaneTokens } from "../../api/types/laneTokens";
import type { UsageLimitWindowKind, UsageLimitsSnapshot } from "../../api/types/usageLimits";
import { collator, t } from "@/i18n";

export type UsageRange = "session" | "week" | "month";

export const usageRanges: readonly UsageRange[] = ["session", "week", "month"];

export const allAgents = "all";

const minuteMs = 60_000;
const sessionMinutes = 5 * 60;
const weekMinutes = 7 * 24 * 60;
const monthMinutes = 30 * 24 * 60;

export interface UsageRow {
  key: string;
  lane: LaneTokens;
  percent: number;
}

interface UsageTotals {
  tokens: number;
  costUsd: number | null;
  costEstimated: boolean;
}

function floorToMinute(time: number): number {
  return Math.floor(time / minuteMs) * minuteMs;
}

function ago(now: number, minutes: number): number {
  return floorToMinute(now - minutes * minuteMs);
}

function windowStart(snapshot: UsageLimitsSnapshot, kind: UsageLimitWindowKind, minutes: number, now: number): number | null {
  const window = snapshot.windows.find((candidate) => candidate.kind === kind && candidate.resetsAt !== null);
  const resetsAt = window?.resetsAt ? Date.parse(window.resetsAt) : Number.NaN;
  const start = resetsAt - (window?.windowMinutes ?? minutes) * minuteMs;
  return Number.isFinite(start) && resetsAt > now && start <= now ? start : null;
}

function earliest(starts: (number | null)[], fallback: number): number {
  const known = starts.filter((start): start is number => start !== null);
  return known.length === 0 ? fallback : Math.min(...known);
}

export function usageRangeStart(range: UsageRange, snapshots: UsageLimitsSnapshot[], agentId: string, now: number): string {
  if (range === "month") {
    return new Date(ago(now, monthMinutes)).toISOString();
  }

  const relevant = agentId === allAgents ? snapshots : snapshots.filter((snapshot) => snapshot.agentId === agentId);
  const [kind, minutes]: [UsageLimitWindowKind, number] = range === "session" ? ["Session", sessionMinutes] : ["Weekly", weekMinutes];
  const start = earliest(relevant.map((snapshot) => windowStart(snapshot, kind, minutes, now)), ago(now, minutes));
  return new Date(start).toISOString();
}

export function usageRows(response: GetLaneTokensResponse | null): UsageRow[] {
  const lanes = response?.lanes.filter((lane) => lane.tokens > 0) ?? [];
  const total = lanes.reduce((sum, lane) => sum + lane.tokens, 0);
  return [...lanes]
    .sort((left, right) => right.tokens - left.tokens || collator().compare(left.laneName, right.laneName))
    .map((lane) => ({ key: `${lane.laneId}|${lane.agentId}`, lane, percent: total > 0 ? (lane.tokens / total) * 100 : 0 }));
}

export function usageTotals(rows: UsageRow[]): UsageTotals {
  const priced = rows.filter((row) => row.lane.costUsd !== null);
  return {
    tokens: rows.reduce((sum, row) => sum + row.lane.tokens, 0),
    costUsd: priced.length === 0 ? null : priced.reduce((sum, row) => sum + (row.lane.costUsd ?? 0), 0),
    costEstimated: priced.some((row) => row.lane.costEstimated)
  };
}

export function usageShareLabel(percent: number): string {
  if (percent > 0 && percent < 1) {
    return t("repositories.usage.shareBelowOne");
  }

  return t("repositories.usage.sharePercent", { percent: Math.round(percent) });
}
