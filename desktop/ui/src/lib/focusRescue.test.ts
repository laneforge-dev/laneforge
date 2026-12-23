import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { waitFor } from "@testing-library/react";
import { firstFocusable, registerFocusFallback, setPageFocusFallback, startFocusRescue, takeOverLostTextFocus } from "./focusRescue";

function button(label: string, parent: HTMLElement = document.body): HTMLButtonElement {
  const element = document.createElement("button");
  element.textContent = label;
  parent.append(element);
  return element;
}

function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, 10));
}

describe("focusRescue", () => {
  let stop: () => void;

  beforeEach(() => {
    stop = startFocusRescue();
  });

  afterEach(() => {
    stop();
    document.body.innerHTML = "";
    window.location.hash = "";
  });

  it("moves_focus_to_the_registered_fallback_when_the_focused_element_is_removed", async () => {
    const opener = button("Lane row");
    const panel = document.createElement("aside");
    document.body.append(panel);
    const close = button("Close", panel);
    const unregister = registerFocusFallback(panel, () => opener);

    close.focus();
    panel.remove();

    await waitFor(() => expect(opener).toHaveFocus());
    unregister();
  });

  it("moves_focus_to_the_registered_fallback_when_the_focused_element_becomes_inert", async () => {
    const composer = document.createElement("textarea");
    document.body.append(composer);
    const dock = document.createElement("div");
    document.body.append(dock);
    const card = document.createElement("div");
    dock.append(card);
    const allow = button("Allow", card);
    registerFocusFallback(dock, () => firstFocusable(dock) ?? composer);

    allow.focus();
    card.setAttribute("inert", "");
    allow.blur();

    await waitFor(() => expect(composer).toHaveFocus());
  });

  it("returns_to_the_previous_focus_when_nothing_is_registered", async () => {
    const field = document.createElement("textarea");
    document.body.append(field);
    const toast = document.createElement("section");
    document.body.append(toast);
    const undo = button("Undo", toast);

    field.focus();
    undo.focus();
    toast.remove();

    await waitFor(() => expect(field).toHaveFocus());
  });

  it("hands_off_to_the_page_fallback_after_a_route_change", async () => {
    const heading = document.createElement("h2");
    heading.tabIndex = -1;
    document.body.append(heading);
    const pageFallback = vi.fn(() => heading.focus());
    const unregister = setPageFocusFallback(pageFallback);
    const previous = button("Rail link");
    const row = button("Lane row");

    previous.focus();
    row.focus();
    window.location.hash = "#/tasks";
    row.remove();

    await waitFor(() => expect(heading).toHaveFocus());
    expect(pageFallback).toHaveBeenCalledTimes(1);
    unregister();
  });

  it("leaves_an_intentional_blur_alone", async () => {
    const first = button("First");
    const second = button("Second");

    first.focus();
    second.focus();
    second.blur();
    await settle();

    expect(document.activeElement).toBe(document.body);
  });

  it("skips_disabled_and_hidden_candidates", () => {
    const container = document.createElement("div");
    document.body.append(container);
    button("Disabled", container).disabled = true;
    const hidden = document.createElement("div");
    hidden.hidden = true;
    container.append(hidden);
    button("Hidden", hidden);
    const enabled = button("Enabled", container);

    expect(firstFocusable(container)).toBe(enabled);
  });

  it("lets_a_new_composer_take_over_the_focus_of_the_one_it_replaces", async () => {
    const other = button("Lane row");
    const composer = document.createElement("textarea");
    document.body.append(composer);
    other.focus();
    composer.focus();

    composer.remove();
    await waitFor(() => expect(other).toHaveFocus());
    const successor = document.createElement("textarea");
    document.body.append(successor);
    takeOverLostTextFocus(successor);

    expect(successor).toHaveFocus();
  });

  it("does_not_pull_the_focus_into_a_new_composer_when_the_user_is_elsewhere", async () => {
    const other = button("Lane row");
    const composer = document.createElement("textarea");
    document.body.append(composer);
    composer.focus();
    other.focus();

    composer.remove();
    await settle();
    const successor = document.createElement("textarea");
    document.body.append(successor);
    takeOverLostTextFocus(successor);

    expect(other).toHaveFocus();
  });
});
