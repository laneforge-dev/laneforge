import { describe, expect, it } from "vitest";
import { appCommands } from "./appCommands";
import { runMenuCommand, shortcutCommand } from "./menuCommands";

function keyDown(key: string, shift = false): KeyboardEvent {
  return new KeyboardEvent("keydown", { key, code: `Key${key.toUpperCase()}`, metaKey: true, shiftKey: shift });
}

describe("menuCommands", () => {
  it("names_the_repositories_command_and_drops_sessions", () => {
    expect(Object.keys(appCommands)).not.toContain("sessions");
    expect(appCommands.repositories).toEqual({ id: "repositories", label: "Repositories", shortcut: { key: "r" } });
    expect(Object.keys(appCommands)).not.toContain("agents");
    expect(Object.keys(appCommands)).not.toContain("radar");
  });

  it("maps_the_shortcuts_to_the_new_commands", () => {
    expect(shortcutCommand(keyDown("a", true))).toBeNull();
    expect(shortcutCommand(keyDown("r"))).toBe("repositories");
  });

  it("opens_the_repositories_page", () => {
    window.location.hash = "#/cockpit";
    runMenuCommand("repositories");
    expect(window.location.hash).toBe("#/repositories");
  });
});
