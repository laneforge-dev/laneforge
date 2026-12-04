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

export function keyLabel(combo: KeyCombo, platform: Platform = currentPlatform()): string {
  if (platform === "mac") {
    return `${combo.alt ? "⌥" : ""}${combo.shift ? "⇧" : ""}${combo.mod ? "⌘" : ""}${combo.key}`;
  }

  return [combo.mod && "Ctrl", combo.alt && "Alt", combo.shift && "Shift", combo.key].filter(Boolean).join("+");
}
