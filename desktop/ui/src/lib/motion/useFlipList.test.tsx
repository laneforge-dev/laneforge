import { render } from "@testing-library/react";
import { useRef } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { motionStagger } from "./tokens";
import { flipGhostAttribute, maxAnimatedItems, useFlipList } from "./useFlipList";

function List({ items, withIds = false }: { items: string[]; withIds?: boolean }) {
  const ref = useRef<HTMLDivElement>(null);
  useFlipList(ref, items);
  return (
    <div ref={ref}>
      {items.map((item) => (
        <div key={item} data-flip-key={item} id={withIds ? `row-${item}` : undefined}>
          {withIds ? <span id={`label-${item}`}>{item}</span> : item}
        </div>
      ))}
    </div>
  );
}

function Staggered({ items }: { items: string[] }) {
  const ref = useRef<HTMLDivElement>(null);
  useFlipList(ref, items, { staggerOnEnter: true });
  return (
    <div ref={ref}>
      {items.map((item) => (
        <div key={item} data-flip-key={item}>
          {item}
        </div>
      ))}
    </div>
  );
}

function liveTargets(animate: ReturnType<typeof vi.fn>) {
  return animate.mock.contexts.map((element) => (element as HTMLElement).dataset.flipKey).filter((key) => key !== undefined);
}

function keyframesOf(animate: ReturnType<typeof vi.fn>, key: string) {
  const index = animate.mock.contexts.findIndex((element) => (element as HTMLElement).dataset.flipKey === key);
  return animate.mock.calls[index][0] as Keyframe[];
}

function Tracked({ items, trigger, hidden = [] }: { items: string[]; trigger: string; hidden?: string[] }) {
  const ref = useRef<HTMLDivElement>(null);
  useFlipList(ref, trigger);
  return (
    <div ref={ref}>
      {items.map((item) => (
        <div key={item} data-flip-key={item} hidden={hidden.includes(item)}>
          {item}
        </div>
      ))}
    </div>
  );
}

function Grouped({ groups }: { groups: Record<string, string[]> }) {
  const ref = useRef<HTMLDivElement>(null);
  useFlipList(ref, groups);
  return (
    <div ref={ref}>
      {Object.entries(groups).map(([group, items]) => (
        <section key={group} data-flip-group={group}>
          {items.map((item) => (
            <div key={item} data-flip-key={item}>
              {item}
            </div>
          ))}
        </section>
      ))}
    </div>
  );
}

function stubColumns(groups: () => Record<string, string[]>) {
  return vi.spyOn(Element.prototype, "getBoundingClientRect").mockImplementation(function (this: Element) {
    const key = (this as HTMLElement).dataset?.flipKey;
    const columns = Object.values(groups());
    const column = key === undefined ? -1 : columns.findIndex((items) => items.includes(key));
    const left = Math.max(column, 0) * 200;
    const top = column < 0 ? 0 : columns[column].indexOf(key ?? "") * 40;
    return { top, left, right: left + 100, bottom: top + 40, width: 100, height: 40, x: left, y: top, toJSON: () => ({}) } as DOMRect;
  });
}

const originalAnimate = Element.prototype.animate;

function stubLayout(order: () => string[]) {
  return vi.spyOn(Element.prototype, "getBoundingClientRect").mockImplementation(function (this: Element) {
    const key = (this as HTMLElement).dataset?.flipKey;
    const top = key === undefined ? 0 : order().indexOf(key) * 40;
    return { top, left: 0, right: 100, bottom: top + 40, width: 100, height: 40, x: 0, y: top, toJSON: () => ({}) } as DOMRect;
  });
}

describe("useFlipList", () => {
  let animate: ReturnType<typeof vi.fn>;
  let animations: { onfinish: (() => void) | null; oncancel: (() => void) | null; playState: string; cancel: ReturnType<typeof vi.fn> }[];

  beforeEach(() => {
    animations = [];
    animate = vi.fn(() => {
      const animation = { onfinish: null as (() => void) | null, oncancel: null as (() => void) | null, playState: "running", cancel: vi.fn() };
      animations.push(animation);
      return animation;
    });
    Element.prototype.animate = animate as unknown as typeof Element.prototype.animate;
    window.matchMedia = vi.fn().mockReturnValue({ matches: false }) as unknown as typeof window.matchMedia;
  });

  afterEach(() => {
    Element.prototype.animate = originalAnimate;
    vi.restoreAllMocks();
  });

  it("does_not_animate_on_first_render", () => {
    let current = ["a", "b"];
    stubLayout(() => current);
    render(<List items={current} />);
    expect(animate).not.toHaveBeenCalled();
  });

  it("staggers_the_first_items_once_when_asked_and_caps_the_delay", () => {
    const keys = ["a", "b", "c", "d", "e", "f", "g", "h"];
    let current: string[] = [];
    stubLayout(() => current);
    const view = render(<Staggered items={current} />);
    expect(animate).not.toHaveBeenCalled();

    current = keys;
    view.rerender(<Staggered items={current} />);

    expect(liveTargets(animate)).toEqual(keys);
    const delays = animate.mock.calls.map((call) => (call[1] as KeyframeAnimationOptions).delay);
    expect(delays).toEqual([0, 1, 2, 3, 4, 5, 5, 5].map((step) => step * motionStagger));

    animate.mockClear();
    current = [...keys, "i"];
    view.rerender(<Staggered items={current} />);
    expect(liveTargets(animate)).toEqual(["i"]);
  });

  it("slides_remaining_items_and_fades_in_new_ones_after_a_filter_change", () => {
    let current = ["a", "b", "c"];
    stubLayout(() => current);
    const view = render(<List items={current} />);

    current = ["c", "d"];
    view.rerender(<List items={current} />);

    expect(liveTargets(animate)).toEqual(["c", "d"]);
    expect(keyframesOf(animate, "c")).toEqual([{ transform: "translate(0px, 80px)" }, { transform: "none" }]);
    expect(keyframesOf(animate, "d")[0]).toMatchObject({ opacity: 0 });
  });

  it("fades_out_ghosts_of_leaving_items_and_removes_them_when_done", () => {
    let current = ["a", "b", "c"];
    stubLayout(() => current);
    const view = render(<List items={current} />);

    current = ["c"];
    view.rerender(<List items={current} />);

    const ghosts = Array.from(view.container.querySelectorAll<HTMLElement>(`[${flipGhostAttribute}]`));
    expect(ghosts.map((ghost) => ghost.textContent)).toEqual(["a", "b"]);
    expect(ghosts[1].style).toMatchObject({ position: "absolute", top: "40px", width: "100px", height: "40px", pointerEvents: "none" });
    expect(ghosts[0]).toHaveAttribute("aria-hidden", "true");
    expect(ghosts[0].inert).toBe(true);
    expect(ghosts[0]).not.toHaveAttribute("data-flip-key");
    expect((view.container.firstChild as HTMLElement).style.position).toBe("relative");
    expect(keyframesOf(animate, "c")).toEqual([{ transform: "translate(0px, 80px)" }, { transform: "none" }]);

    for (const animation of animations) {
      animation.onfinish?.();
    }

    expect(view.container.querySelectorAll(`[${flipGhostAttribute}]`)).toHaveLength(0);
    expect((view.container.firstChild as HTMLElement).style.position).toBe("");
  });

  it("leaves_no_ghosts_when_every_item_leaves_so_the_empty_state_shows_alone", () => {
    let current = ["a", "b"];
    stubLayout(() => current);
    const view = render(<List items={current} />);

    current = [];
    view.rerender(<List items={current} />);

    expect(view.container.querySelectorAll(`[${flipGhostAttribute}]`)).toHaveLength(0);
    expect(animate).not.toHaveBeenCalled();
  });

  it("drops_running_ghosts_on_the_next_change", () => {
    let current = ["a", "b", "c"];
    stubLayout(() => current);
    const view = render(<List items={current} />);

    current = ["c"];
    view.rerender(<List items={current} />);
    current = ["c", "d"];
    view.rerender(<List items={current} />);

    expect(view.container.querySelectorAll(`[${flipGhostAttribute}]`)).toHaveLength(0);
  });

  it("strips_ids_from_ghosts", () => {
    let current = ["a", "b"];
    stubLayout(() => current);
    const view = render(<List items={current} withIds />);

    current = ["b"];
    view.rerender(<List items={current} withIds />);

    const ghost = view.container.querySelector(`[${flipGhostAttribute}]`);
    expect(ghost).not.toBeNull();
    expect(ghost?.querySelector("[id]")).toBeNull();
    expect(document.querySelectorAll("#label-a")).toHaveLength(0);
  });

  it("measures_on_every_render_but_only_animates_when_the_trigger_changes", () => {
    let current = ["a", "b"];
    stubLayout(() => current);
    const view = render(<Tracked items={current} trigger="one" />);

    current = ["b", "a"];
    view.rerender(<Tracked items={current} trigger="one" />);
    expect(animate).not.toHaveBeenCalled();

    view.rerender(<Tracked items={current} trigger="two" />);
    expect(animate).not.toHaveBeenCalled();

    current = ["a", "b"];
    view.rerender(<Tracked items={current} trigger="three" />);
    expect(liveTargets(animate)).toEqual(["a", "b"]);
  });

  it("skips_lists_above_the_item_limit", () => {
    let current = Array.from({ length: maxAnimatedItems + 1 }, (_, index) => `item-${index}`);
    stubLayout(() => current);
    const view = render(<List items={current} />);

    current = [...current.slice(1), "extra"];
    view.rerender(<List items={current} />);

    expect(animate).not.toHaveBeenCalled();
  });

  it("treats_hidden_items_as_entering_when_they_appear", () => {
    stubLayout(() => ["a", "b"]);
    const view = render(<Tracked items={["a", "b"]} hidden={["b"]} trigger="one" />);

    view.rerender(<Tracked items={["a", "b"]} hidden={[]} trigger="two" />);

    expect(liveTargets(animate)).toEqual(["b"]);
    expect(animate.mock.calls[0][0][0]).toMatchObject({ opacity: 0 });
  });

  it("stays_still_when_reduced_motion_is_requested", () => {
    window.matchMedia = vi.fn().mockReturnValue({ matches: true }) as unknown as typeof window.matchMedia;
    let current = ["a", "b"];
    stubLayout(() => current);
    const view = render(<List items={current} />);

    current = ["b"];
    view.rerender(<List items={current} />);

    expect(animate).not.toHaveBeenCalled();
    expect(view.container.querySelectorAll(`[${flipGhostAttribute}]`)).toHaveLength(0);
  });

  it("fades_an_item_in_from_the_top_and_leaves_a_ghost_when_its_group_changes", () => {
    let current: Record<string, string[]> = { todo: ["a"], doing: ["b", "c"] };
    stubColumns(() => current);
    const view = render(<Grouped groups={current} />);

    current = { todo: ["b", "a"], doing: ["c"] };
    view.rerender(<Grouped groups={current} />);

    expect(keyframesOf(animate, "b")).toEqual([
      { opacity: 0, transform: "translateY(-8px)" },
      { opacity: 1, transform: "none" }
    ]);
    expect(keyframesOf(animate, "a")).toEqual([{ transform: "translate(0px, -40px)" }, { transform: "none" }]);
    expect(keyframesOf(animate, "c")).toEqual([{ transform: "translate(0px, 40px)" }, { transform: "none" }]);
    const ghosts = Array.from(view.container.querySelectorAll<HTMLElement>(`[${flipGhostAttribute}]`));
    expect(ghosts.map((ghost) => ghost.textContent)).toEqual(["b"]);
    expect(ghosts[0].style).toMatchObject({ left: "200px", top: "0px" });
  });

  it("measures_layout_without_the_running_translate_of_an_item", () => {
    let current = ["a", "b"];
    const offsets = new Map<string, string>();
    vi.spyOn(Element.prototype, "getBoundingClientRect").mockImplementation(function (this: Element) {
      const key = (this as HTMLElement).dataset?.flipKey;
      const shift = key === undefined ? 0 : Number(/matrix\(1, 0, 0, 1, 0, (-?\d+)\)/.exec(offsets.get(key) ?? "")?.[1] ?? 0);
      const top = (key === undefined ? 0 : current.indexOf(key) * 40) + shift;
      return { top, left: 0, right: 100, bottom: top + 40, width: 100, height: 40, x: 0, y: top, toJSON: () => ({}) } as DOMRect;
    });
    const computed = window.getComputedStyle;
    vi.spyOn(window, "getComputedStyle").mockImplementation((element: Element) => {
      const key = (element as HTMLElement).dataset?.flipKey;
      return key !== undefined && offsets.has(key) ? ({ transform: offsets.get(key) } as CSSStyleDeclaration) : computed(element);
    });
    const view = render(<Tracked items={current} trigger="one" />);

    current = ["b", "a"];
    view.rerender(<Tracked items={current} trigger="two" />);
    expect(keyframesOf(animate, "b")).toEqual([{ transform: "translate(0px, 40px)" }, { transform: "none" }]);
    offsets.set("b", "matrix(1, 0, 0, 1, 0, 30)");
    offsets.set("a", "matrix(1, 0, 0, 1, 0, -30)");

    animate.mockClear();
    view.rerender(<Tracked items={current} trigger="three" />);
    expect(animate).not.toHaveBeenCalled();

    current = ["a", "b"];
    view.rerender(<Tracked items={current} trigger="four" />);
    expect(keyframesOf(animate, "b")).toEqual([{ transform: "translate(0px, -10px)" }, { transform: "none" }]);
    expect(keyframesOf(animate, "a")).toEqual([{ transform: "translate(0px, 10px)" }, { transform: "none" }]);
    expect(animations[0].cancel).toHaveBeenCalled();
    expect(animations[1].cancel).toHaveBeenCalled();
  });
});
