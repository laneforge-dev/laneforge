import type { KeyCombo } from "../../lib/keys";

export const taskPickerShortcut: KeyCombo = { key: "T", mod: true };

export function isTaskPickerShortcut(event: Pick<KeyboardEvent, "key" | "metaKey" | "ctrlKey" | "shiftKey" | "altKey">): boolean {
  return (event.metaKey || event.ctrlKey) && !event.shiftKey && !event.altKey && event.key.toLowerCase() === "t";
}
