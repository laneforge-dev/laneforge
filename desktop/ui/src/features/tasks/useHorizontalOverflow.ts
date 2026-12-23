import { useEffect, useState, type RefObject } from "react";

interface HorizontalOverflow {
  before: boolean;
  after: boolean;
}

const tolerance = 1;

export function horizontalOverflowOf(element: Pick<HTMLElement, "scrollLeft" | "scrollWidth" | "clientWidth">): HorizontalOverflow {
  const hidden = element.scrollWidth - element.clientWidth;
  return { before: element.scrollLeft > tolerance, after: element.scrollLeft < hidden - tolerance };
}

export function useHorizontalOverflow(ref: RefObject<HTMLElement | null>, contentKey: unknown): HorizontalOverflow {
  const [overflow, setOverflow] = useState<HorizontalOverflow>({ before: false, after: false });

  useEffect(() => {
    const element = ref.current;
    if (!element) {
      return;
    }

    const update = () => {
      const next = horizontalOverflowOf(element);
      setOverflow((current) => (current.before === next.before && current.after === next.after ? current : next));
    };
    update();
    element.addEventListener("scroll", update, { passive: true });
    const observer = typeof ResizeObserver === "undefined" ? null : new ResizeObserver(update);
    observer?.observe(element);
    return () => {
      element.removeEventListener("scroll", update);
      observer?.disconnect();
    };
  }, [ref, contentKey]);

  return overflow;
}
