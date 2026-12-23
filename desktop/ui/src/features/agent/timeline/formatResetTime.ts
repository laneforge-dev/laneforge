import { dateTimeFormat } from "@/i18n";

const timeOptions: Intl.DateTimeFormatOptions = { hour: "2-digit", minute: "2-digit" };
const dateTimeOptions: Intl.DateTimeFormatOptions = { month: "short", day: "numeric", hour: "2-digit", minute: "2-digit" };

export function formatResetTime(resetsAt: number): string {
  const date = new Date(resetsAt * 1000);
  const sameDay = date.toDateString() === new Date().toDateString();
  return dateTimeFormat(sameDay ? timeOptions : dateTimeOptions).format(date);
}
