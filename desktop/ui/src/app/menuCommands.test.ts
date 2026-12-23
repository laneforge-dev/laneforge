import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import { afterEach, describe, expect, it } from "vitest";
import { appCommands } from "./appCommands";
import { runMenuCommand, shortcutCommand } from "./menuCommands";
import { limitsPanelStore } from "../state/limitsPanel";
import { shortcutsDialogStore } from "../state/shortcutsDialog";
import { uiStore } from "../state/stores";

function keyDown(key: string, shift = false): KeyboardEvent {
  const code = /^[a-z]$/.test(key) ? `Key${key.toUpperCase()}` : key;
  return new KeyboardEvent("keydown", { key, code, metaKey: true, shiftKey: shift });
}

describe("menuCommands", () => {
  afterEach(() => {
    shortcutsDialogStore.set(false);
    uiStore.set((current) => ({ ...current, commandMenuOpen: false }));
    limitsPanelStore.set(false);
  });

  it("offers_only_the_new_pages", () => {
    expect(Object.keys(appCommands)).toEqual(expect.arrayContaining(["home", "tasks", "repositories", "limits", "settings"]));
    for (const legacy of ["cockpit", "needs-you", "usage", "costs", "optimization", "sessions", "agents", "radar"]) {
      expect(Object.keys(appCommands)).not.toContain(legacy);
    }
  });

  it("maps_the_modifier_shortcuts", () => {
    expect(shortcutCommand(keyDown("q", true))).toBeNull();
    expect(shortcutCommand(keyDown("a", true))).toBe("lane-actions");
    expect(shortcutCommand(keyDown("d", true))).toBe("toggle-lane-view");
    expect(shortcutCommand(keyDown("c", true))).toBe("commit-lane");
    expect(shortcutCommand(keyDown("k"))).toBe("command-menu");
    expect(shortcutCommand(keyDown("/"))).toBe("shortcuts");
    expect(shortcutCommand(keyDown("t", true))).toBe("toggle-theme");
    expect(shortcutCommand(keyDown("l", true))).toBe("pick-model");
    expect(shortcutCommand(keyDown("n"))).toBe("new-lane");
  });

  it.each([
    ["home", "#/home"],
    ["tasks", "#/tasks"],
    ["repositories", "#/repositories"],
    ["settings", "#/settings"],
    ["cockpit", "#/home"],
    ["needs-you", "#/home?filter=needs-you"]
  ])("opens_the_page_for_%s", (command, hash) => {
    window.location.hash = "#/settings";
    runMenuCommand(command);
    expect(window.location.hash).toBe(hash);
  });

  it("toggles_the_limits_panel_without_leaving_the_page", () => {
    window.location.hash = "#/settings";

    runMenuCommand("limits");
    expect(limitsPanelStore.get()).toBe(true);
    expect(window.location.hash).toBe("#/settings");

    runMenuCommand("limits");
    expect(limitsPanelStore.get()).toBe(false);
  });

  it("toggles_the_launcher_closed_with_the_same_shortcut", () => {
    runMenuCommand("command-menu");
    runMenuCommand("command-menu");

    expect(uiStore.get().commandMenuOpen).toBe(false);
  });

  it("does_not_stack_overlays_or_navigate_behind_a_modal", () => {
    window.location.hash = "#/settings";
    const dialog = document.createElement("div");
    dialog.setAttribute("data-slot", "dialog-content");
    dialog.setAttribute("data-state", "open");
    document.body.append(dialog);

    runMenuCommand("command-menu");
    runMenuCommand("shortcuts");
    runMenuCommand("tasks");
    runMenuCommand("go-back");

    dialog.remove();
    expect(uiStore.get().commandMenuOpen).toBe(false);
    expect(shortcutsDialogStore.get()).toBe(false);
    expect(window.location.hash).toBe("#/settings");
  });

  it("ignores_commands_while_the_window_is_blocked", () => {
    const overlay = document.createElement("div");
    overlay.setAttribute("data-window-overlay", "");
    document.body.append(overlay);

    runMenuCommand("command-menu");

    overlay.remove();
    expect(uiStore.get().commandMenuOpen).toBe(false);
  });

  it("closes_the_launcher_before_running_a_page_command", () => {
    window.location.hash = "#/settings";
    runMenuCommand("command-menu");

    runMenuCommand("tasks");

    expect(uiStore.get().commandMenuOpen).toBe(false);
    expect(window.location.hash).toBe("#/tasks");
  });

  it("sends_the_menu_submit_shortcut_to_the_focused_field", () => {
    const field = document.createElement("textarea");
    document.body.append(field);
    field.focus();
    const received: KeyboardEvent[] = [];
    field.addEventListener("keydown", (event) => received.push(event));

    runMenuCommand("send-prompt");

    field.remove();
    expect(received).toHaveLength(1);
    expect(received[0].key).toBe("Enter");
    expect(received[0].metaKey || received[0].ctrlKey).toBe(true);
  });

  it("switches_between_launcher_and_shortcuts", () => {
    runMenuCommand("command-menu");
    expect(uiStore.get().commandMenuOpen).toBe(true);

    runMenuCommand("shortcuts");
    expect(shortcutsDialogStore.get()).toBe(true);
    expect(uiStore.get().commandMenuOpen).toBe(false);
  });

  it("knows_every_command_of_the_native_menu", () => {
    const menu = readFileSync(resolve(process.cwd(), "../shell/src/menu.rs"), "utf8");
    const ids = [...menu.matchAll(/&(?:item|plain)\("([^"]+)"/g)].map((match) => match[1]);

    expect(ids.length).toBeGreaterThan(20);
    expect(ids.filter((id) => id !== "send-prompt" && !(id in appCommands))).toEqual([]);
  });

  it("leaves_command_and_control_together_to_the_system", () => {
    expect(shortcutCommand(new KeyboardEvent("keydown", { key: "k", code: "KeyK", metaKey: true, ctrlKey: true }))).toBeNull();
  });
});
