import type { KeyboardEvent } from "react";
import { keyParts, type KeyCombo, type Platform, currentPlatform } from "@/lib/keys";

export type LaneShortcut = "open" | "diff" | "editor" | "copyPath" | "delete" | "resolve";

const combos: Record<LaneShortcut, KeyCombo> = {
  open: { key: "↵" },
  diff: { key: "D" },
  editor: { key: "O", mod: true },
  copyPath: { key: "C", mod: true, alt: true },
  delete: { key: "⌫" },
  resolve: { key: "R", mod: true }
};

export function laneShortcutKeys(shortcut: LaneShortcut, platform: Platform = currentPlatform()): string[] {
  return keyParts(combos[shortcut], platform);
}

function hasMod(event: KeyboardEvent): boolean {
  return event.metaKey || event.ctrlKey;
}

export function laneShortcutOf(event: KeyboardEvent): LaneShortcut | null {
  const mod = hasMod(event);
  if (!mod && !event.altKey && !event.shiftKey) {
    if (event.key === "Enter") {
      return "open";
    }

    if (event.key === "d" || event.key === "D") {
      return "diff";
    }

    if (event.key === "Backspace" || event.key === "Delete") {
      return "delete";
    }

    return null;
  }

  if (mod && !event.shiftKey && !event.altKey && event.code === "KeyO") {
    return "editor";
  }

  if (mod && !event.shiftKey && !event.altKey && event.code === "KeyR") {
    return "resolve";
  }

  if (mod && event.altKey && !event.shiftKey && event.code === "KeyC") {
    return "copyPath";
  }

  return null;
}
