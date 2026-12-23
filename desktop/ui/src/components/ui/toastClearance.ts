import { useEffect, useState } from "react";

export const toastClearanceAttribute = "data-toast-clearance";
export const toastBaseOffsetPx = 24;
const toastGapPx = 12;

export function toastBottomOffset(root: ParentNode, viewportHeight: number): number {
  let offset = toastBaseOffsetPx;
  for (const element of root.querySelectorAll(`[${toastClearanceAttribute}]`)) {
    const box = element.getBoundingClientRect();
    if (box.height === 0 || box.top >= viewportHeight) {
      continue;
    }

    offset = Math.max(offset, Math.ceil(viewportHeight - box.top + toastGapPx));
  }
  return offset;
}

export function useToastBottomOffset(): number {
  const [offset, setOffset] = useState(toastBaseOffsetPx);

  useEffect(() => {
    let frame = 0;
    let observed: Element[] = [];
    const resize = new ResizeObserver(() => schedule());
    const measure = () => {
      frame = 0;
      const current = [...document.querySelectorAll(`[${toastClearanceAttribute}]`)];
      if (current.length !== observed.length || current.some((element, index) => element !== observed[index])) {
        resize.disconnect();
        for (const element of current) {
          resize.observe(element);
        }
        observed = current;
      }
      setOffset(toastBottomOffset(document, window.innerHeight));
    };
    const schedule = () => {
      if (frame === 0) {
        frame = window.requestAnimationFrame(measure);
      }
    };
    const mutations = new MutationObserver(schedule);
    mutations.observe(document.body, { childList: true, subtree: true });
    window.addEventListener("resize", schedule);
    schedule();

    return () => {
      mutations.disconnect();
      resize.disconnect();
      window.removeEventListener("resize", schedule);
      if (frame !== 0) {
        window.cancelAnimationFrame(frame);
      }
    };
  }, []);

  return offset;
}
