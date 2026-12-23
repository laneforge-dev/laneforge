import { useLayoutEffect, type RefObject } from "react";

const scrollObstructionAttribute = "data-scroll-obstruction";

const focusGap = 8;

function obstructedBottom(scroller: HTMLElement): number {
  const obstructions = [...scroller.querySelectorAll<HTMLElement>(`[${scrollObstructionAttribute}]`)];
  return Math.max(0, ...obstructions.map((element) => element.getBoundingClientRect().height));
}

export function useScrollObstructionPadding(scroller: RefObject<HTMLElement | null>, layoutKey: unknown): void {
  useLayoutEffect(() => {
    const element = scroller.current;
    if (!element) {
      return;
    }

    const update = () => {
      const bottom = obstructedBottom(element);
      element.style.scrollPaddingBottom = bottom > 0 ? `${Math.ceil(bottom) + focusGap}px` : "";
    };
    update();
    if (typeof ResizeObserver === "undefined") {
      return;
    }

    const observer = new ResizeObserver(update);
    for (const obstruction of element.querySelectorAll(`[${scrollObstructionAttribute}]`)) {
      observer.observe(obstruction);
    }
    return () => observer.disconnect();
  }, [scroller, layoutKey]);
}
