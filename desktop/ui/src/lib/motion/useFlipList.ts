import { useLayoutEffect, useRef, type RefObject } from "react";
import { enterKeyframes } from "./playEnter";
import { canAnimate } from "./reducedMotion";
import { maxStaggeredItems, motionDuration, motionEase, motionEaseExit, motionShift, motionStagger } from "./tokens";

const moveDuration = motionDuration.slow;
const enterDuration = motionDuration.slow;
const exitDuration = motionDuration.base;
const enterDelay = motionStagger;
const easing = motionEase;
const enterShift = motionShift;
const regroupShift = motionShift * 2;
export const maxAnimatedItems = 200;
const flipSelector = "[data-flip-key]";
export const flipGhostAttribute = "data-flip-ghost";
const flipGroupAttribute = "data-flip-group";

interface Offset {
  x: number;
  y: number;
}

interface Snapshot extends Offset {
  width: number;
  height: number;
  group: string | null;
  element: HTMLElement;
}

interface GhostLayer {
  container: HTMLElement;
  ghosts: Set<HTMLElement>;
  positioned: boolean;
}

type RunningAnimations = WeakMap<HTMLElement, Animation>;

const stillOffset: Offset = { x: 0, y: 0 };

export interface FlipListOptions {
  staggerOnEnter?: boolean;
}

function isRunning(animation: Animation | undefined): animation is Animation {
  return animation?.playState === "running" || animation?.pending === true;
}

function translationOf(element: HTMLElement): Offset {
  const match = /^matrix(3d)?\((.+)\)$/.exec(getComputedStyle(element).transform);
  if (!match) {
    return stillOffset;
  }

  const values = match[2].split(",").map(Number);
  const [x, y] = match[1] ? [values[12], values[13]] : [values[4], values[5]];
  return Number.isFinite(x) && Number.isFinite(y) ? { x, y } : stillOffset;
}

function animationOffset(element: HTMLElement, running: RunningAnimations): Offset {
  return isRunning(running.get(element)) ? translationOf(element) : stillOffset;
}

function groupOf(item: HTMLElement, container: HTMLElement): string | null {
  const owner = item.closest<HTMLElement>(`[${flipGroupAttribute}]`);
  return owner && container.contains(owner) ? owner.getAttribute(flipGroupAttribute) : null;
}

function measure(container: HTMLElement, items: HTMLElement[], running: RunningAnimations) {
  const origin = container.getBoundingClientRect();
  const snapshots = new Map<string, Snapshot>();
  for (const item of items) {
    if (item.closest("[hidden]")) {
      continue;
    }
    const box = item.getBoundingClientRect();
    const offset = animationOffset(item, running);
    snapshots.set(item.dataset.flipKey ?? "", {
      x: box.left - offset.x - origin.left + container.scrollLeft,
      y: box.top - offset.y - origin.top + container.scrollTop,
      width: box.width,
      height: box.height,
      group: groupOf(item, container),
      element: item
    });
  }

  return snapshots;
}

function changedGroup(before: Snapshot | undefined, after: Snapshot | undefined): boolean {
  return before !== undefined && after !== undefined && before.group !== after.group;
}

function track(item: HTMLElement, running: RunningAnimations, animation: Animation) {
  running.get(item)?.cancel();
  running.set(item, animation);
}

function play(items: HTMLElement[], previous: Map<string, Snapshot>, snapshots: Map<string, Snapshot>, running: RunningAnimations) {
  for (const item of items) {
    const key = item.dataset.flipKey ?? "";
    const before = previous.get(key);
    const after = snapshots.get(key);
    if (!after) {
      continue;
    }

    if (!before) {
      track(item, running, item.animate([{ opacity: 0, transform: `translateY(-${enterShift}px)` }, { opacity: 1, transform: "none" }], { duration: enterDuration, easing, delay: enterDelay, fill: "backwards" }));
      continue;
    }

    if (changedGroup(before, after)) {
      track(item, running, item.animate([{ opacity: 0, transform: `translateY(-${regroupShift}px)` }, { opacity: 1, transform: "none" }], { duration: enterDuration, easing, fill: "backwards" }));
      continue;
    }

    const dx = before.x - after.x;
    const dy = before.y - after.y;
    if (Math.abs(dx) <= 0.5 && Math.abs(dy) <= 0.5) {
      continue;
    }

    const offset = before.element === item ? animationOffset(item, running) : stillOffset;
    track(item, running, item.animate([{ transform: `translate(${dx + offset.x}px, ${dy + offset.y}px)` }, { transform: "none" }], { duration: moveDuration, easing }));
  }
}

function ghostOf(snapshot: Snapshot, container: HTMLElement): HTMLElement {
  const ghost = snapshot.element.cloneNode(true) as HTMLElement;
  for (const node of [ghost, ...ghost.querySelectorAll<HTMLElement>("[id], [data-flip-key], [hidden]")]) {
    node.removeAttribute("id");
    node.removeAttribute("data-flip-key");
    node.removeAttribute("hidden");
  }
  ghost.setAttribute(flipGhostAttribute, "");
  ghost.setAttribute("aria-hidden", "true");
  ghost.inert = true;
  Object.assign(ghost.style, {
    position: "absolute",
    left: `${snapshot.x - container.clientLeft}px`,
    top: `${snapshot.y - container.clientTop}px`,
    width: `${snapshot.width}px`,
    height: `${snapshot.height}px`,
    margin: "0",
    pointerEvents: "none",
    listStyle: "none",
    boxSizing: "border-box"
  });
  return ghost;
}

function clearGhosts(layer: GhostLayer | null) {
  if (!layer) {
    return;
  }
  for (const ghost of layer.ghosts) {
    ghost.remove();
  }
  layer.ghosts.clear();
  if (layer.positioned) {
    layer.container.style.position = "";
    layer.positioned = false;
  }
}

function exit(container: HTMLElement, previous: Map<string, Snapshot>, snapshots: Map<string, Snapshot>): GhostLayer | null {
  const leaving = [...previous].filter(([key, snapshot]) => !snapshots.has(key) || changedGroup(snapshot, snapshots.get(key))).map(([, snapshot]) => snapshot);
  if (leaving.length === 0) {
    return null;
  }

  const positioned = getComputedStyle(container).position === "static";
  if (positioned) {
    container.style.position = "relative";
  }
  const layer: GhostLayer = { container, ghosts: new Set(), positioned };
  for (const snapshot of leaving) {
    const ghost = ghostOf(snapshot, container);
    container.appendChild(ghost);
    layer.ghosts.add(ghost);
    const animation = ghost.animate(
      [
        { opacity: 1, transform: "translateY(0) scale(1)" },
        { opacity: 0, transform: `translateY(-${enterShift}px) scale(.98)` }
      ],
      { duration: exitDuration, easing: motionEaseExit, fill: "forwards" }
    );
    const done = () => {
      ghost.remove();
      layer.ghosts.delete(ghost);
      if (layer.ghosts.size === 0 && layer.positioned) {
        container.style.position = "";
        layer.positioned = false;
      }
    };
    animation.onfinish = done;
    animation.oncancel = done;
  }

  return layer;
}

function staggerIn(items: HTMLElement[], snapshots: Map<string, Snapshot>, running: RunningAnimations) {
  const visible = items.filter((item) => snapshots.has(item.dataset.flipKey ?? ""));
  visible.forEach((item, index) => {
    const delay = Math.min(index, maxStaggeredItems - 1) * motionStagger;
    track(item, running, item.animate(enterKeyframes.rise, { duration: enterDuration, easing, delay, fill: "backwards" }));
  });
}

export function useFlipList(containerRef: RefObject<HTMLElement | null>, trigger: unknown, { staggerOnEnter = false }: FlipListOptions = {}) {
  const last = useRef<Map<string, Snapshot> | null>(null);
  const entered = useRef(!staggerOnEnter);
  const lastTrigger = useRef<{ value: unknown } | null>(null);
  const ghosts = useRef<GhostLayer | null>(null);
  const running = useRef<RunningAnimations>(new WeakMap());

  useLayoutEffect(() => {
    const container = containerRef.current;
    const changed = lastTrigger.current !== null && !Object.is(lastTrigger.current.value, trigger);
    lastTrigger.current = { value: trigger };
    if (changed || container !== ghosts.current?.container) {
      clearGhosts(ghosts.current);
      ghosts.current = null;
    }
    if (!container) {
      last.current = null;
      return;
    }

    const items = Array.from(container.querySelectorAll<HTMLElement>(flipSelector));
    if (items.length > maxAnimatedItems) {
      last.current = null;
      return;
    }

    const snapshots = measure(container, items, running.current);
    const previous = last.current;
    last.current = snapshots;
    if (!entered.current && snapshots.size > 0) {
      entered.current = true;
      if (canAnimate()) {
        staggerIn(items, snapshots, running.current);
      }
      return;
    }
    if (!changed || !previous || !canAnimate()) {
      return;
    }

    ghosts.current = snapshots.size === 0 ? null : exit(container, previous, snapshots);
    play(items, previous, snapshots, running.current);
  });

  useLayoutEffect(
    () => () => {
      clearGhosts(ghosts.current);
      ghosts.current = null;
    },
    []
  );
}
