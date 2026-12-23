import { useLayoutEffect, useState, type RefObject } from "react";

interface SingleLineParts {
  row: RefObject<HTMLElement | null>;
  fixed: RefObject<HTMLElement | null>;
  flexible: RefObject<HTMLElement | null>;
  shrinking: RefObject<HTMLElement | null>;
  shrinkingMin: number;
}

function width(element: Element): number {
  return element.getBoundingClientRect().width;
}

export function singleLineFits(available: number, fixed: number, gap: number, flexibleMin: number): boolean {
  return fixed + gap + flexibleMin <= available + 0.5;
}

function minimumWidth(container: HTMLElement, shrinking: HTMLElement, shrinkingMin: number): number {
  const children = [...container.children];
  const gap = parseFloat(getComputedStyle(container).columnGap) || 0;
  const others = children.filter((child) => child !== shrinking).reduce((total, child) => total + width(child), 0);
  return others + gap * Math.max(children.length - 1, 0) + shrinkingMin;
}

export function useSingleLine({ row, fixed, flexible, shrinking, shrinkingMin }: SingleLineParts): boolean {
  const [fits, setFits] = useState(true);

  useLayoutEffect(() => {
    const line = row.current;
    const left = fixed.current;
    const right = flexible.current;
    const field = shrinking.current;
    if (!line || !left || !right || !field) {
      return;
    }

    const measure = () => {
      const style = getComputedStyle(line);
      const available = width(line) - (parseFloat(style.paddingLeft) || 0) - (parseFloat(style.paddingRight) || 0);
      setFits(singleLineFits(available, width(left), parseFloat(style.columnGap) || 0, minimumWidth(right, field, shrinkingMin)));
    };
    measure();
    if (typeof ResizeObserver === "undefined") {
      return;
    }

    const observer = new ResizeObserver(measure);
    for (const element of [line, left, right]) {
      observer.observe(element);
    }
    return () => observer.disconnect();
  }, [row, fixed, flexible, shrinking, shrinkingMin]);

  return fits;
}
