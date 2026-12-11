import { describe, expect, it } from "vitest";
import { appCommands, shortcutLabel } from "./appCommands";

describe("shortcutLabel", () => {
  it("shortcutLabel_should_use_symbols_on_macos", () => {
    expect(shortcutLabel(appCommands.repositories.shortcut, "mac")).toBe("⌘R");
    expect(shortcutLabel(appCommands.costs.shortcut, "mac")).toBe("⇧⌘C");
    expect(shortcutLabel(appCommands["toggle-sidebar"].shortcut, "mac")).toBe("⌥⌘S");
  });

  it("shortcutLabel_should_use_ctrl_on_windows", () => {
    expect(shortcutLabel(appCommands.repositories.shortcut, "windows")).toBe("Ctrl+R");
    expect(shortcutLabel(appCommands.costs.shortcut, "windows")).toBe("Ctrl+Shift+C");
    expect(shortcutLabel(appCommands["toggle-sidebar"].shortcut, "windows")).toBe("Ctrl+Alt+S");
    expect(shortcutLabel(appCommands.settings.shortcut, "windows")).toBe("Ctrl+,");
  });

  it("shortcutLabel_should_be_empty_without_a_shortcut", () => {
    expect(shortcutLabel(undefined, "windows")).toBe("");
  });
});
