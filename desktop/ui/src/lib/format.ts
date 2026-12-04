const relative = new Intl.RelativeTimeFormat("en", { numeric: "auto" });
const compact = new Intl.NumberFormat("en-US", { notation: "compact", maximumFractionDigits: 1 });

export const estimatedCostHint = "Estimated from tokens with list prices. Codex doesn't report cost.";

export function relativeTime(iso: string, now: number = Date.now()): string {
  const seconds = Math.round((new Date(iso).getTime() - now) / 1000);
  const absolute = Math.abs(seconds);
  if (absolute < 45) {
    return "just now";
  }

  if (absolute < 3600) {
    return relative.format(Math.round(seconds / 60), "minute");
  }

  if (absolute < 86400) {
    return relative.format(Math.round(seconds / 3600), "hour");
  }

  return relative.format(Math.round(seconds / 86400), "day");
}

export function formatCost(costUsd: number | null, estimated = false): string {
  if (costUsd === null) {
    return "—";
  }

  const prefix = estimated ? "≈" : "";
  const digits = costUsd > 0 && costUsd < 0.01 ? 3 : 2;
  return `${prefix}$${costUsd.toFixed(digits)}`;
}

export function formatCredits(credits: number): string {
  return credits.toLocaleString("en-US", { maximumFractionDigits: 3 });
}

export function isMostlyEstimated(totalUsd: number, estimatedUsd: number): boolean {
  return totalUsd > 0 && estimatedUsd / totalUsd >= 0.01;
}

export function formatTokens(tokens: number): string {
  return compact.format(tokens);
}

export function folderName(path: string): string {
  const trimmed = path.replace(/\/+$/, "");
  return trimmed.slice(trimmed.lastIndexOf("/") + 1) || trimmed;
}

export function vendorLabel(vendor: "ClaudeCode" | "Codex"): string {
  return vendor === "ClaudeCode" ? "Claude Code" : "Codex";
}

export function shortAge(iso: string, now: number): string {
  const minutes = Math.floor((now - Date.parse(iso)) / 60_000);
  if (minutes < 1) {
    return "now";
  }

  if (minutes < 60) {
    return `${minutes}m`;
  }

  const hours = Math.floor(minutes / 60);
  return hours < 24 ? `${hours}h` : `${Math.floor(hours / 24)}d`;
}
