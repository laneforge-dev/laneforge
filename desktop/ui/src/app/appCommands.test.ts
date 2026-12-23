import { describe, expect, it } from "vitest";
import { appCommands, commandForSequence, sequenceLabel, shortcutLabel } from "./appCommands";

describe("shortcutLabel", () => {
  it("shortcutLabel_should_use_symbols_on_macos", () => {
    expect(shortcutLabel(appCommands["toggle-theme"].shortcut, "mac")).toBe("⇧⌘T");
    expect(shortcutLabel(appCommands["toggle-sidebar"].shortcut, "mac")).toBe("⌥⌘S");
  });

  it("shortcutLabel_should_use_ctrl_on_windows", () => {
    expect(shortcutLabel(appCommands["toggle-theme"].shortcut, "windows")).toBe("Ctrl+Shift+T");
    expect(shortcutLabel(appCommands["toggle-sidebar"].shortcut, "windows")).toBe("Ctrl+Alt+S");
    expect(shortcutLabel(appCommands.settings.shortcut, "windows")).toBe("Ctrl+,");
  });

  it("shortcutLabel_should_be_empty_without_a_shortcut", () => {
    expect(shortcutLabel(undefined, "windows")).toBe("");
  });
});

describe("sequences", () => {
  it("navigates_the_rail_pages_with_g_sequences", () => {
    expect(["h", "t", "r", "u", "s"].map(commandForSequence)).toEqual(["home", "tasks", "repositories", "limits", "settings"]);
    expect(commandForSequence("x")).toBeNull();
  });

  it("labels_pages_without_a_modifier_shortcut_by_their_sequence", () => {
    expect(sequenceLabel("h")).toBe("G H");
  });
});

describe("modifier shortcuts", () => {
  it("binds_each_combination_to_one_command", () => {
    const combos = Object.values(appCommands)
      .filter((command) => command.shortcut)
      .map((command) => shortcutLabel(command.shortcut, "mac"));

    expect(new Set(combos).size).toBe(combos.length);
  });
});
