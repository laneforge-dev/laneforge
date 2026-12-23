import { afterEach, describe, expect, it, vi } from "vitest";
import { openActiveModelPicker, registerModelPicker } from "./modelPickerShortcut";

function layer(): HTMLElement {
  const element = document.createElement("div");
  element.setAttribute("data-slot", "dialog-content");
  element.setAttribute("data-state", "open");
  document.body.append(element);
  return element;
}

function anchorIn(parent: HTMLElement): HTMLElement {
  const anchor = document.createElement("button");
  parent.append(anchor);
  return anchor;
}

describe("modelPickerShortcut", () => {
  const cleanups: (() => void)[] = [];

  afterEach(() => {
    cleanups.splice(0).forEach((cleanup) => cleanup());
    document.body.replaceChildren();
  });

  it("opens_the_latest_picker_when_no_dialog_is_open", () => {
    const first = vi.fn();
    const second = vi.fn();
    cleanups.push(registerModelPicker(first, () => anchorIn(document.body)), registerModelPicker(second, () => anchorIn(document.body)));

    expect(openActiveModelPicker()).toBe(true);
    expect(second).toHaveBeenCalledOnce();
    expect(first).not.toHaveBeenCalled();
  });

  it("opens_only_a_picker_inside_the_top_most_dialog", () => {
    const lower = layer();
    const lowerPicker = vi.fn();
    const lowerAnchor = anchorIn(lower);
    cleanups.push(registerModelPicker(lowerPicker, () => lowerAnchor));
    const upper = layer();

    expect(openActiveModelPicker()).toBe(false);
    expect(lowerPicker).not.toHaveBeenCalled();

    const upperPicker = vi.fn();
    const upperAnchor = anchorIn(upper);
    cleanups.push(registerModelPicker(upperPicker, () => upperAnchor));

    expect(openActiveModelPicker()).toBe(true);
    expect(upperPicker).toHaveBeenCalledOnce();

    upper.setAttribute("data-state", "closed");
    expect(openActiveModelPicker()).toBe(true);
    expect(lowerPicker).toHaveBeenCalledOnce();
  });

  it("does_not_open_a_page_picker_under_a_dialog", () => {
    const pagePicker = vi.fn();
    const anchor = anchorIn(document.body);
    cleanups.push(registerModelPicker(pagePicker, () => anchor));
    layer();

    expect(openActiveModelPicker()).toBe(false);
    expect(pagePicker).not.toHaveBeenCalled();
  });
});
