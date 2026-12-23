import { afterEach, describe, expect, it } from "vitest";
import { toastBaseOffsetPx, toastBottomOffset } from "./toastClearance";

function bar(top: number, height: number): HTMLElement {
  const element = document.createElement("div");
  element.setAttribute("data-toast-clearance", "");
  element.getBoundingClientRect = () => ({ top, height, bottom: top + height, left: 0, right: 0, width: 0, x: 0, y: top, toJSON: () => ({}) });
  document.body.appendChild(element);
  return element;
}

describe("toastBottomOffset", () => {
  afterEach(() => {
    document.body.innerHTML = "";
  });

  it("keeps_the_base_offset_without_a_bottom_bar", () => {
    expect(toastBottomOffset(document, 900)).toBe(toastBaseOffsetPx);
  });

  it("lifts_toasts_above_the_tallest_bottom_bar", () => {
    bar(780, 104);
    bar(820, 64);

    expect(toastBottomOffset(document, 900)).toBe(900 - 780 + 12);
  });

  it("ignores_hidden_and_offscreen_bars", () => {
    bar(700, 0);
    bar(950, 80);

    expect(toastBottomOffset(document, 900)).toBe(toastBaseOffsetPx);
  });
});
