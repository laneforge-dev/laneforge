import type { KeyboardEvent } from "react";

export function isComposerSend(event: KeyboardEvent<HTMLElement>): boolean {
  return event.key === "Enter" && (event.metaKey || event.ctrlKey) && !event.altKey && !event.nativeEvent.isComposing;
}
