import { useEffect, useRef, type RefObject } from "react";

const edgeGap = 8;

function offsetWithin(element: HTMLElement, container: HTMLElement): number {
  let top = 0;
  let current: Element | null = element;
  while (current instanceof HTMLElement && current !== container) {
    top += current.offsetTop;
    current = current.offsetParent;
  }
  return top;
}

function currentRows(content: HTMLElement): HTMLElement[] {
  return [...content.querySelectorAll<HTMLElement>('[data-sidebar-item][aria-current="page"]')];
}

function reveal(content: HTMLElement): void {
  const container = content.closest<HTMLElement>("nav");
  if (!container) {
    return;
  }

  const visibleTop = container.scrollTop;
  const visibleBottom = visibleTop + container.clientHeight;
  const moves = currentRows(content).map((row) => {
    const top = offsetWithin(row, container);
    const bottom = top + row.offsetHeight;
    if (top < visibleTop) {
      return top - edgeGap - visibleTop;
    }
    return bottom > visibleBottom ? bottom + edgeGap - visibleBottom : 0;
  });
  const [nearest] = moves.sort((left, right) => Math.abs(left) - Math.abs(right));
  if (nearest) {
    container.scrollTop = visibleTop + nearest;
  }
}

export function useRevealCurrentLane(content: RefObject<HTMLElement | null>, laneKey: string | null): void {
  const revealed = useRef<string | null>(null);

  useEffect(() => {
    const element = content.current;
    const rows = element ? currentRows(element) : [];
    if (!element || !laneKey || revealed.current === laneKey || rows.length === 0) {
      return;
    }

    let active = true;
    const opening = rows.flatMap((row) => row.closest("[role=group]")?.getAnimations?.() ?? []);
    void Promise.allSettled(opening.map((animation) => animation.finished)).then(() => {
      if (active) {
        revealed.current = laneKey;
        reveal(element);
      }
    });
    return () => {
      active = false;
    };
  }, [content, laneKey]);
}
