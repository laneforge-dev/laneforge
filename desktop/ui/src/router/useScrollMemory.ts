import { useLayoutEffect, useRef, type RefObject } from "react";
import { lastNavigationKind } from "./navigationService";
import { formatRoute } from "./route";
import { useRoute } from "./useRoute";

interface Attachment {
  element: HTMLElement;
  key: string;
  detach: () => void;
}

const positions = new Map<string, number>();
const restoreWindowMs = 1000;
const userScrollEvents = ["wheel", "pointerdown", "keydown", "touchstart"] as const;
const nothing = () => undefined;

function restore(element: HTMLElement, target: number): () => void {
  element.scrollTop = target;
  if (element.scrollTop >= target - 1 || typeof ResizeObserver === "undefined") {
    return nothing;
  }

  const content = new ResizeObserver(() => {
    element.scrollTop = target;
    if (element.scrollTop >= target - 1) {
      stop();
    }
  });
  const timer = window.setTimeout(() => stop(), restoreWindowMs);
  const stop = () => {
    content.disconnect();
    window.clearTimeout(timer);
    for (const event of userScrollEvents) {
      element.removeEventListener(event, stop);
    }
  };
  content.observe(element);
  for (const child of Array.from(element.children)) {
    content.observe(child);
  }
  for (const event of userScrollEvents) {
    element.addEventListener(event, stop, { passive: true });
  }
  return stop;
}

function attach(element: HTMLElement, key: string): Attachment {
  const saved = positions.get(key);
  const stopRestoring = saved !== undefined && lastNavigationKind() === "traverse" ? restore(element, saved) : nothing;
  const remember = () => positions.set(key, element.scrollTop);
  element.addEventListener("scroll", remember, { passive: true });
  return {
    element,
    key,
    detach: () => {
      stopRestoring();
      element.removeEventListener("scroll", remember);
    }
  };
}

export function useScrollMemory(container: RefObject<HTMLElement | null>, scope = ""): void {
  const route = useRoute();
  const key = `${formatRoute(route)}\u0000${scope}`;
  const attachment = useRef<Attachment | null>(null);

  useLayoutEffect(() => {
    const element = container.current;
    const current = attachment.current;
    if (current?.element === element && current.key === key) {
      return;
    }
    current?.detach();
    attachment.current = element ? attach(element, key) : null;
  });

  useLayoutEffect(
    () => () => {
      attachment.current?.detach();
      attachment.current = null;
    },
    []
  );
}
