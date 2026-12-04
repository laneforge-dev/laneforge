import type { CostQuery } from "../../api/types/costs";

export type CostPeriod = "today" | "week" | "month" | "30d";

export const costPeriods: { value: CostPeriod; label: string }[] = [
  { value: "today", label: "Today" },
  { value: "week", label: "7 days" },
  { value: "30d", label: "30 days" }
];

export function costQuery(period: CostPeriod, now: Date = new Date(), repositoryId: string | null = null): CostQuery {
  const start = new Date(now);
  start.setHours(0, 0, 0, 0);
  switch (period) {
    case "week":
      start.setDate(start.getDate() - 6);
      break;
    case "30d":
      start.setDate(start.getDate() - 29);
      break;
    case "month":
      start.setDate(1);
      break;
  }

  const end = new Date(now.getTime() + 60_000);
  return {
    from: start.toISOString(),
    to: end.toISOString(),
    tzOffset: -now.getTimezoneOffset(),
    repositoryId
  };
}

export function periodDays(period: CostPeriod, now: Date = new Date()): string[] {
  const query = costQuery(period, now);
  const days: string[] = [];
  const cursor = new Date(query.from);
  while (cursor <= now) {
    days.push(localDay(cursor));
    cursor.setDate(cursor.getDate() + 1);
  }

  return days;
}

export function localDay(date: Date): string {
  const month = String(date.getMonth() + 1).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");
  return `${date.getFullYear()}-${month}-${day}`;
}
