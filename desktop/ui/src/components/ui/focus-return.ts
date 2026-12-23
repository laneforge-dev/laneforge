import { useRef, type FocusEvent, type KeyboardEvent, type PointerEvent } from "react";
import { focusQuietly, lastInputWasPointer } from "@/lib/inputModality";

interface FocusReturnHandlers<T extends HTMLElement> {
  onOpenAutoFocus?: (event: Event) => void;
  onCloseAutoFocus?: (event: Event) => void;
  onPointerDownCapture?: (event: PointerEvent<T>) => void;
  onKeyDownCapture?: (event: KeyboardEvent<T>) => void;
  onFocusCapture?: (event: FocusEvent<T>) => void;
}

const focusHistoryLimit = 8;
const focusHistory: HTMLElement[] = [];
const recentFocusLossWindowMs = 400;
let focusLostAt = Number.NEGATIVE_INFINITY;

if (typeof document !== "undefined") {
  document.addEventListener(
    "focusin",
    (event) => {
      const target = event.target;
      if (target instanceof HTMLElement && target !== document.body) {
        const known = focusHistory.indexOf(target);
        if (known >= 0) {
          focusHistory.splice(known, 1);
        }
        focusHistory.push(target);
        if (focusHistory.length > focusHistoryLimit) {
          focusHistory.shift();
        }
      }
    },
    true
  );
  document.addEventListener(
    "focusout",
    () => {
      focusLostAt = performance.now();
    },
    true
  );
}

interface Opener {
  element: HTMLElement;
  visible: boolean;
}

function showsFocusRing(element: HTMLElement) {
  try {
    return element.matches(":focus-visible");
  } catch {
    return true;
  }
}

function openerCandidate(container: EventTarget | null, history: "recent" | "any"): Opener | null {
  const inside = (element: Element) => container instanceof Node && container.contains(element);
  const active = document.activeElement;
  if (active instanceof HTMLElement && active !== document.body && !inside(active)) {
    return { element: active, visible: showsFocusRing(active) };
  }

  const recent = performance.now() - focusLostAt <= recentFocusLossWindowMs;
  if (history === "recent" && !recent) {
    return null;
  }

  for (let index = focusHistory.length - 1; index >= 0; index -= 1) {
    const candidate = focusHistory[index];
    if (candidate.isConnected && !inside(candidate)) {
      return { element: candidate, visible: recent };
    }
  }

  return null;
}

function triggerOf(container: EventTarget | null): HTMLElement | null {
  if (!(container instanceof HTMLElement) || !container.id) {
    return null;
  }
  const id = typeof CSS !== "undefined" && typeof CSS.escape === "function" ? CSS.escape(container.id) : container.id;
  return document.querySelector<HTMLElement>(`[aria-controls="${id}"]`);
}

export function useFocusReturn<T extends HTMLElement = HTMLDivElement>({
  onOpenAutoFocus,
  onCloseAutoFocus,
  onPointerDownCapture,
  onKeyDownCapture,
  onFocusCapture,
  restore = "always"
}: FocusReturnHandlers<T> & { restore?: "always" | "afterPointer" }) {
  const opener = useRef<Opener | null>(null);
  const usedPointer = useRef(false);
  const openedByPointer = useRef(false);
  const tracking = useRef(false);

  return {
    onOpenAutoFocus: (event: Event) => {
      if (!tracking.current) {
        opener.current = openerCandidate(event.currentTarget ?? event.target, "recent");
        openedByPointer.current = lastInputWasPointer();
        tracking.current = true;
      }
      usedPointer.current = false;
      onOpenAutoFocus?.(event);
    },
    onCloseAutoFocus: (event: Event) => {
      onCloseAutoFocus?.(event);
      const remembered = opener.current;
      opener.current = null;
      tracking.current = false;
      const replacement =
        restore === "always" && remembered && !remembered.element.isConnected ? openerCandidate(event.currentTarget ?? event.target, "any") : null;
      const target = (openedByPointer.current ? triggerOf(event.currentTarget ?? event.target) : null) ?? replacement?.element ?? remembered?.element;
      const visible = (remembered?.visible ?? false) && !openedByPointer.current && !usedPointer.current;
      if (event.defaultPrevented || !target?.isConnected || target.closest("[inert]")) {
        return;
      }
      if (restore === "afterPointer" && !usedPointer.current && !openedByPointer.current) {
        return;
      }
      event.preventDefault();
      if (visible) {
        target.focus({ focusVisible: true } as FocusOptions);
      } else {
        focusQuietly(target);
      }
    },
    onPointerDownCapture: (event: PointerEvent<T>) => {
      usedPointer.current = true;
      onPointerDownCapture?.(event);
    },
    onKeyDownCapture: (event: KeyboardEvent<T>) => {
      usedPointer.current = false;
      onKeyDownCapture?.(event);
    },
    onFocusCapture: (event: FocusEvent<T>) => {
      if (!tracking.current) {
        opener.current = openerCandidate(event.currentTarget, "recent");
        openedByPointer.current = lastInputWasPointer();
        tracking.current = true;
        usedPointer.current = false;
      }
      onFocusCapture?.(event);
    }
  };
}
