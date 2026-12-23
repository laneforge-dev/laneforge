import { afterEach, describe, expect, it } from "vitest";
import { focusCameFromKeyboardNavigation, quietFocusAttribute } from "./inputModality";

function press(target: Element) {
  target.dispatchEvent(new Event("pointerdown", { bubbles: true }));
}

function typeKey(key: string) {
  document.dispatchEvent(new KeyboardEvent("keydown", { key, bubbles: true }));
}

function releaseKey(key: string) {
  document.dispatchEvent(new KeyboardEvent("keyup", { key, bubbles: true }));
}

describe("inputModality", () => {
  afterEach(() => {
    document.body.innerHTML = "";
  });

  it("keeps_focus_quiet_when_a_pointer_led_to_it", () => {
    const opener = document.createElement("button");
    const target = document.createElement("button");
    document.body.append(opener, target);

    press(opener);
    target.focus();

    expect(target).toHaveAttribute(quietFocusAttribute);
  });

  it("shows_focus_after_keyboard_use", () => {
    const opener = document.createElement("button");
    const target = document.createElement("button");
    document.body.append(opener, target);

    press(opener);
    target.focus();
    typeKey("Tab");

    expect(target).not.toHaveAttribute(quietFocusAttribute);

    opener.focus();
    expect(opener).not.toHaveAttribute(quietFocusAttribute);
  });

  it("ignores_modifier_keys", () => {
    const target = document.createElement("button");
    document.body.append(target);

    press(target);
    target.focus();
    typeKey("Shift");

    expect(target).toHaveAttribute(quietFocusAttribute);
  });

  it("shows_the_field_focus_of_a_clicked_text_field", () => {
    const field = document.createElement("input");
    document.body.append(field);

    press(field);
    field.focus();

    expect(field).not.toHaveAttribute(quietFocusAttribute);
  });

  it("keeps_a_text_field_quiet_when_another_control_focused_it", () => {
    const button = document.createElement("button");
    const field = document.createElement("textarea");
    document.body.append(button, field);

    press(button);
    field.focus();

    expect(field).toHaveAttribute(quietFocusAttribute);
  });

  it("drops_the_marker_on_blur", () => {
    const target = document.createElement("button");
    document.body.append(target);

    press(target);
    target.focus();
    target.blur();

    expect(target).not.toHaveAttribute(quietFocusAttribute);
  });

  it("counts_only_a_held_navigation_key_as_keyboard_navigation", () => {
    typeKey("Tab");
    expect(focusCameFromKeyboardNavigation()).toBe(true);

    releaseKey("Tab");
    expect(focusCameFromKeyboardNavigation()).toBe(false);

    typeKey("m");
    expect(focusCameFromKeyboardNavigation()).toBe(false);

    typeKey("Escape");
    expect(focusCameFromKeyboardNavigation()).toBe(false);

    typeKey("Tab");
    press(document.body);
    expect(focusCameFromKeyboardNavigation()).toBe(false);
  });
});
