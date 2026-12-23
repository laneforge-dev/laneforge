import { useEffect, useLayoutEffect, useRef } from "react";
import { openModalCountStore } from "@/components/ui/toast-layer";
import { firstFocusable, focusWithModality, setPageFocusFallback } from "@/lib/focusRescue";

export const pageHeadingAttribute = "data-page-heading";

const maxWaitMs = 2000;
const dialogSelector = "[role=dialog], [role=alertdialog]";

let committedHash: string | null = null;
let pendingRequest = 0;

function pageHeading(): HTMLElement | null {
  const main = document.querySelector<HTMLElement>("main");
  return main?.querySelector<HTMLElement>(`[${pageHeadingAttribute}]`) ?? firstFocusable(main);
}

function dialogOpen(): boolean {
  return document.querySelector(dialogSelector) !== null;
}

function focusIsLost(): boolean {
  const active = document.activeElement;
  return active === null || active === document.body || !active.isConnected;
}

function focusPageHeading(onlyWhileFocusIsLost: boolean): void {
  const request = ++pendingRequest;
  const startedAt = performance.now();
  const attempt = () => {
    if (request !== pendingRequest || (onlyWhileFocusIsLost && !focusIsLost())) {
      return;
    }

    const heading = pageHeading();
    if (committedHash === window.location.hash && heading && !dialogOpen()) {
      focusWithModality(heading);
      return;
    }

    if (performance.now() - startedAt < maxWaitMs) {
      requestAnimationFrame(attempt);
    }
  };
  requestAnimationFrame(attempt);
}

export function requestPageHeadingFocus(): void {
  focusPageHeading(false);
}

function recoverLostFocus(): void {
  focusPageHeading(true);
}

function restoreFocusAfterModalsClosed(): () => void {
  let previous = openModalCountStore.get();
  return openModalCountStore.subscribe(() => {
    const count = openModalCountStore.get();
    const closedLast = previous > 0 && count === 0;
    previous = count;
    if (!closedLast) {
      return;
    }

    setTimeout(() => {
      if (focusIsLost() && !dialogOpen()) {
        recoverLostFocus();
      }
    });
  });
}

export function usePageHeadingFocus(routeKey: string): void {
  const previousRoute = useRef<string | null>(null);

  useLayoutEffect(() => {
    committedHash = window.location.hash;
    const changed = previousRoute.current !== null && previousRoute.current !== routeKey;
    previousRoute.current = routeKey;
    if (changed && focusIsLost()) {
      recoverLostFocus();
    }
  }, [routeKey]);

  useEffect(restoreFocusAfterModalsClosed, []);
  useEffect(() => setPageFocusFallback(recoverLostFocus), []);
}
