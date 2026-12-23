import { useEffect, useRef } from "react";
import { overlayOpen } from "./overlays";

export interface PageShortcut {
  key: string;
  shift?: boolean;
}

function isTyping(target: EventTarget | null): boolean {
  return target instanceof HTMLElement && (target.isContentEditable || ["INPUT", "TEXTAREA", "SELECT"].includes(target.tagName));
}

export function usePageShortcut(shortcut: PageShortcut, run: () => void, enabled = true): void {
  const latest = useRef(run);
  latest.current = run;

  useEffect(() => {
    if (!enabled) {
      return;
    }
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.defaultPrevented || event.repeat || event.metaKey || event.ctrlKey || event.altKey) {
        return;
      }
      if (event.shiftKey !== (shortcut.shift ?? false) || event.key.toLowerCase() !== shortcut.key.toLowerCase()) {
        return;
      }
      if (isTyping(event.target) || overlayOpen()) {
        return;
      }
      event.preventDefault();
      latest.current();
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [enabled, shortcut.key, shortcut.shift]);
}
