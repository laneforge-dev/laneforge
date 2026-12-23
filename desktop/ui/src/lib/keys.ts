export type Platform = "mac" | "windows";

export interface KeyCombo {
  key: string;
  mod?: boolean;
  shift?: boolean;
  alt?: boolean;
}

export function currentPlatform(): Platform {
  return typeof navigator !== "undefined" && /Windows/i.test(navigator.userAgent) ? "windows" : "mac";
}

export function keyParts(combo: KeyCombo, platform: Platform = currentPlatform()): string[] {
  if (platform === "mac") {
    return [combo.alt && "⌥", combo.shift && "⇧", combo.mod && "⌘", combo.key].filter((part): part is string => Boolean(part));
  }

  return [combo.mod && "Ctrl", combo.alt && "Alt", combo.shift && "Shift", combo.key].filter((part): part is string => Boolean(part));
}

export function keyLabel(combo: KeyCombo, platform: Platform = currentPlatform()): string {
  return keyParts(combo, platform).join(platform === "mac" ? "" : "+");
}

const ariaKeyNames: Record<string, string> = {
  "⌘": "Meta",
  "⌃": "Control",
  Ctrl: "Control",
  "⌥": "Alt",
  "⇧": "Shift",
  "↵": "Enter",
  "↩": "Enter",
  "⌫": "Backspace",
  Esc: "Escape"
};

export function ariaKeyShortcuts(parts: string[]): string {
  return parts.map((part) => ariaKeyNames[part] ?? part).join("+");
}
