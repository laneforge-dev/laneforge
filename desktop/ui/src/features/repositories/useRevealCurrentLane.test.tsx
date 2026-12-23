import { act, render } from "@testing-library/react";
import { useRef, type ReactElement } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { useRevealCurrentLane } from "./useRevealCurrentLane";

const rowHeight = 28;

function Tree({ rows, current }: { rows: number; current: number | null }) {
  const content = useRef<HTMLDivElement>(null);
  useRevealCurrentLane(content, current === null ? null : `repo/${current}`);
  return (
    <nav>
      <div ref={content}>
        {Array.from({ length: rows }, (_, index) => (
          <button key={index} type="button" data-sidebar-item="" data-index={index} aria-current={index === current ? "page" : undefined} />
        ))}
      </div>
    </nav>
  );
}

async function show(ui: ReactElement, rerender?: (ui: ReactElement) => void) {
  const view = rerender ? null : render(ui);
  rerender?.(ui);
  await act(async () => undefined);
  return view!;
}

describe("useRevealCurrentLane", () => {
  beforeEach(() => {
    vi.spyOn(HTMLElement.prototype, "offsetTop", "get").mockImplementation(function (this: HTMLElement) {
      return Number(this.dataset.index ?? 0) * rowHeight;
    });
    vi.spyOn(HTMLElement.prototype, "offsetHeight", "get").mockReturnValue(rowHeight);
    vi.spyOn(Element.prototype, "clientHeight", "get").mockReturnValue(280);
  });

  afterEach(() => vi.restoreAllMocks());

  it("scrolls_a_selected_lane_below_the_fold_into_view", async () => {
    const { container } = await show(<Tree rows={40} current={30} />);

    expect(container.querySelector("nav")!.scrollTop).toBe(31 * rowHeight + 8 - 280);
  });

  it("leaves_the_list_alone_when_the_lane_is_visible_or_the_user_scrolls_away", async () => {
    const { container, rerender } = await show(<Tree rows={40} current={3} />);
    const nav = container.querySelector("nav")!;
    expect(nav.scrollTop).toBe(0);

    nav.scrollTop = 500;
    await show(<Tree rows={41} current={3} />, rerender);
    expect(nav.scrollTop).toBe(500);
  });
});
