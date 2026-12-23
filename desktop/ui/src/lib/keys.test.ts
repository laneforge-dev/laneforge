import { afterEach, describe, expect, it, vi } from "vitest";
import { ariaKeyShortcuts, currentPlatform, keyLabel, keyParts } from "./keys";

describe("keyLabel", () => {
  it("keyLabel_should_use_symbols_on_macos", () => {
    expect(keyLabel({ key: "F", mod: true }, "mac")).toBe("⌘F");
    expect(keyLabel({ key: "S", mod: true, alt: true }, "mac")).toBe("⌥⌘S");
    expect(keyLabel({ key: "A", mod: true, shift: true }, "mac")).toBe("⇧⌘A");
    expect(keyLabel({ key: "R", mod: true, alt: true, shift: true }, "mac")).toBe("⌥⇧⌘R");
    expect(keyLabel({ key: "↩", shift: true }, "mac")).toBe("⇧↩");
  });

  it("keyLabel_should_use_words_on_windows", () => {
    expect(keyLabel({ key: "F", mod: true }, "windows")).toBe("Ctrl+F");
    expect(keyLabel({ key: "S", mod: true, alt: true }, "windows")).toBe("Ctrl+Alt+S");
    expect(keyLabel({ key: "A", mod: true, shift: true }, "windows")).toBe("Ctrl+Shift+A");
    expect(keyLabel({ key: "R", mod: true, alt: true, shift: true }, "windows")).toBe("Ctrl+Alt+Shift+R");
    expect(keyLabel({ key: "↩", shift: true }, "windows")).toBe("Shift+↩");
  });
});

describe("currentPlatform", () => {
  afterEach(() => vi.restoreAllMocks());

  it("currentPlatform_should_detect_windows_from_the_user_agent", () => {
    vi.spyOn(navigator, "userAgent", "get").mockReturnValue("Mozilla/5.0 (Windows NT 10.0; Win64; x64) Edg/140.0");
    expect(currentPlatform()).toBe("windows");
  });

  it("currentPlatform_should_default_to_macos", () => {
    vi.spyOn(navigator, "userAgent", "get").mockReturnValue("Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7)");
    expect(currentPlatform()).toBe("mac");
  });
});

describe("ariaKeyShortcuts", () => {
  it.each([
    [keyParts({ key: "C", mod: true, shift: true }, "mac"), "Shift+Meta+C"],
    [keyParts({ key: "C", mod: true, shift: true }, "windows"), "Control+Shift+C"],
    [keyParts({ key: "S", mod: true, alt: true }, "mac"), "Alt+Meta+S"],
    [["⇧", "⌫"], "Shift+Backspace"],
    [["?"], "?"]
  ])("ariaKeyShortcuts_should_map_%j_to_%s", (keys, expected) => {
    expect(ariaKeyShortcuts(keys)).toBe(expected);
  });
});
