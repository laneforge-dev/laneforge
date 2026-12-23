import { dateTimeFormat, numberFormat, relativeTimeFormat, t } from "@/i18n";
import { baseName } from "./paths";

const relativeOptions: Intl.RelativeTimeFormatOptions = { numeric: "auto" };
const compactOptions: Intl.NumberFormatOptions = { notation: "compact", maximumFractionDigits: 1 };
const centsOptions: Intl.NumberFormatOptions = { style: "currency", currency: "USD", minimumFractionDigits: 2, maximumFractionDigits: 2 };
const subCentOptions: Intl.NumberFormatOptions = { style: "currency", currency: "USD", minimumFractionDigits: 3, maximumFractionDigits: 3 };
const ageOptions: Record<"minute" | "hour" | "day", Intl.NumberFormatOptions> = {
  minute: { style: "unit", unit: "minute", unitDisplay: "narrow" },
  hour: { style: "unit", unit: "hour", unitDisplay: "narrow" },
  day: { style: "unit", unit: "day", unitDisplay: "narrow" }
};

const longAgeOptions: Record<"minute" | "hour" | "day", Intl.NumberFormatOptions> = {
  minute: { style: "unit", unit: "minute", unitDisplay: "short" },
  hour: { style: "unit", unit: "hour", unitDisplay: "short" },
  day: { style: "unit", unit: "day", unitDisplay: "long" }
};
const clockOptions: Intl.DateTimeFormatOptions = { hour: "numeric", minute: "2-digit" };
const dateClockOptions: Intl.DateTimeFormatOptions = { day: "numeric", month: "short", hour: "numeric", minute: "2-digit" };

export function estimatedCostHint(): string {
  return t("format.estimatedCostHint");
}

export function formatCount(value: number): string {
  return numberFormat().format(value);
}

function absoluteTime(iso: string): string {
  return dateTimeFormat(dateClockOptions).format(new Date(iso));
}

function clockTime(iso: string, now: number = Date.now()): string {
  const date = new Date(iso);
  return date.toDateString() === new Date(now).toDateString() ? dateTimeFormat(clockOptions).format(date) : absoluteTime(iso);
}

export function lastActivityHint(iso: string, now: number = Date.now()): string {
  return t("format.lastActivity", { relative: relativeTime(iso, now), time: absoluteTime(iso) });
}

export function waitingHint(iso: string, now: number = Date.now()): string {
  const minutes = Math.floor((now - Date.parse(iso)) / 60_000);
  if (minutes < 1) {
    return t("format.waitingNow", { time: clockTime(iso, now) });
  }

  return t("format.waiting", { duration: longAge(minutes), time: clockTime(iso, now) });
}

export function detectedHint(iso: string, now: number = Date.now()): string {
  return t("format.detected", { time: clockTime(iso, now) });
}

function longAge(minutes: number): string {
  if (minutes < 60) {
    return numberFormat(longAgeOptions.minute).format(minutes);
  }

  const hours = Math.floor(minutes / 60);
  return hours < 24 ? numberFormat(longAgeOptions.hour).format(hours) : numberFormat(longAgeOptions.day).format(Math.floor(hours / 24));
}

export function relativeTime(iso: string, now: number = Date.now()): string {
  const seconds = Math.round((new Date(iso).getTime() - now) / 1000);
  const absolute = Math.abs(seconds);
  if (absolute < 45) {
    return t("format.justNow");
  }

  if (absolute < 3600) {
    return relativeTimeFormat(relativeOptions).format(Math.round(seconds / 60), "minute");
  }

  if (absolute < 86400) {
    return relativeTimeFormat(relativeOptions).format(Math.round(seconds / 3600), "hour");
  }

  return relativeTimeFormat(relativeOptions).format(Math.round(seconds / 86400), "day");
}

export function formatCost(costUsd: number | null, estimated = false): string {
  if (costUsd === null) {
    return t("format.missing");
  }

  const value = numberFormat(costUsd > 0 && costUsd < 0.01 ? subCentOptions : centsOptions).format(costUsd);
  return estimated ? t("format.estimated", { value }) : value;
}

export function formatTokens(tokens: number): string {
  return numberFormat(compactOptions).format(tokens);
}

export function folderName(path: string): string {
  return baseName(path);
}

export function shortPath(path: string, keep = 2): string {
  const separator = path.includes("\\") && !path.includes("/") ? "\\" : "/";
  const parts = path.replace(/[\\/]+$/, "").split(/[\\/]/).filter(Boolean);
  return parts.length <= keep ? path : `…${separator}${parts.slice(-keep).join(separator)}`;
}

export function shortAge(iso: string, now: number): string {
  const minutes = Math.floor((now - Date.parse(iso)) / 60_000);
  if (minutes < 1) {
    return t("format.now");
  }

  if (minutes < 60) {
    return numberFormat(ageOptions.minute).format(minutes);
  }

  const hours = Math.floor(minutes / 60);
  return hours < 24 ? numberFormat(ageOptions.hour).format(hours) : numberFormat(ageOptions.day).format(Math.floor(hours / 24));
}
