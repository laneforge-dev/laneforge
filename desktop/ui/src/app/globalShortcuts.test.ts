import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { createShortcutHandler, sequenceTimeoutMs, webHandlesModifier } from "./globalShortcuts";

function press(handler: (event: KeyboardEvent) => void, key: string, init: KeyboardEventInit = {}, target: EventTarget = document.body) {
  const event = new KeyboardEvent("keydown", { key, cancelable: true, ...init });
  Object.defineProperty(event, "target", { value: target });
  handler(event);
  return event;
}

describe("createShortcutHandler", () => {
  const run = vi.fn();
  const onPendingChange = vi.fn();

  beforeEach(() => {
    vi.useFakeTimers();
    run.mockReset();
    onPendingChange.mockReset();
  });

  afterEach(() => {
    vi.useRealTimers();
    document.body.innerHTML = "";
  });

  it("runs_a_page_command_after_g_and_a_letter", () => {
    const { onKeyDown } = createShortcutHandler({ run, onPendingChange, handlesModifier: () => true });

    press(onKeyDown, "g");
    expect(onPendingChange).toHaveBeenLastCalledWith(true);
    const event = press(onKeyDown, "t");

    expect(run).toHaveBeenCalledWith("tasks");
    expect(event.defaultPrevented).toBe(true);
    expect(onPendingChange).toHaveBeenLastCalledWith(false);
  });

  it("forgets_the_leader_after_the_timeout", () => {
    const { onKeyDown } = createShortcutHandler({ run, onPendingChange, handlesModifier: () => true });

    press(onKeyDown, "g");
    vi.advanceTimersByTime(sequenceTimeoutMs);
    press(onKeyDown, "h");

    expect(run).not.toHaveBeenCalled();
    expect(onPendingChange).toHaveBeenLastCalledWith(false);
  });

  it("opens_the_shortcuts_with_a_question_mark", () => {
    const { onKeyDown } = createShortcutHandler({ run, onPendingChange, handlesModifier: () => true });

    press(onKeyDown, "?", { shiftKey: true });

    expect(run).toHaveBeenCalledWith("shortcuts");
  });

  it("ignores_single_keys_while_typing_or_in_a_dialog", () => {
    const { onKeyDown } = createShortcutHandler({ run, onPendingChange, handlesModifier: () => true });
    const input = document.createElement("input");
    document.body.append(input);

    press(onKeyDown, "g", {}, input);
    press(onKeyDown, "?", {}, input);
    expect(onPendingChange).not.toHaveBeenCalled();

    input.remove();
    const dialog = document.createElement("div");
    dialog.setAttribute("role", "dialog");
    document.body.append(dialog);
    press(onKeyDown, "?");

    expect(run).not.toHaveBeenCalled();
  });

  it("leaves_native_menu_shortcuts_to_the_macos_menu_but_handles_the_rest", () => {
    const browser = createShortcutHandler({ run, onPendingChange, handlesModifier: webHandlesModifier(false) });
    press(browser.onKeyDown, "k", { metaKey: true, code: "KeyK" });
    expect(run).toHaveBeenCalledWith("command-menu");

    run.mockReset();
    const mac = createShortcutHandler({ run, onPendingChange, handlesModifier: webHandlesModifier(true) });
    press(mac.onKeyDown, "k", { metaKey: true, code: "KeyK" });
    expect(run).not.toHaveBeenCalled();
    press(mac.onKeyDown, "[", { metaKey: true, code: "BracketLeft" });
    expect(run).toHaveBeenCalledWith("go-back");
  });

  it("runs_ctrl_shortcuts_on_windows", () => {
    const windows = createShortcutHandler({ run, onPendingChange, handlesModifier: webHandlesModifier(false) });

    press(windows.onKeyDown, "n", { ctrlKey: true, code: "KeyN" });
    press(windows.onKeyDown, ",", { ctrlKey: true, code: "Comma" });

    expect(run.mock.calls).toEqual([["new-lane"], ["settings"]]);
  });

  it("matches_punctuation_shortcuts_on_other_keyboard_layouts", () => {
    const { onKeyDown } = createShortcutHandler({ run, onPendingChange, handlesModifier: () => true });

    press(onKeyDown, "/", { metaKey: true, shiftKey: true, code: "Digit7" });
    press(onKeyDown, "[", { ctrlKey: true, altKey: true, code: "Digit8" });
    press(onKeyDown, "-", { metaKey: true, code: "Slash" });

    expect(run.mock.calls).toEqual([["shortcuts"], ["go-back"]]);
  });

  it("ignores_single_keys_and_repeats_while_an_overlay_is_open", () => {
    const { onKeyDown } = createShortcutHandler({ run, onPendingChange, handlesModifier: () => true });
    const menu = document.createElement("div");
    menu.setAttribute("data-slot", "select-content");
    document.body.append(menu);

    press(onKeyDown, "?");
    menu.remove();
    press(onKeyDown, "?", { repeat: true });

    expect(run).not.toHaveBeenCalled();
  });
});
