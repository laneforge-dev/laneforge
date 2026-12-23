import { useEffect, useMemo, useSyncExternalStore } from "react";
import { flushSync } from "react-dom";
import { runViewTransition } from "../lib/motion";
import { lastNavigationKind, replaceRoute } from "./navigationService";
import { openLimitsPanel } from "../state/limitsPanel";
import { isLimitsLink, parseRoute, redirectTarget, type Route } from "./route";
import { routeTransitionPlan } from "./routeTransition";

export { navigate, replaceRoute } from "./navigationService";

const routeListeners = new Set<() => void>();
let shownHash: string | null = null;
let heldHash: string | null = null;

function notifyRoute(): void {
  for (const listener of routeListeners) {
    listener();
  }
}

function showHash(): void {
  heldHash = null;
  flushSync(notifyRoute);
}

function onRouteHashChange(): void {
  const previous = shownHash;
  const next = window.location.hash;
  shownHash = next;
  const plan = previous === null ? null : routeTransitionPlan(parseRoute(previous), parseRoute(next), lastNavigationKind() === "traverse");
  if (!plan) {
    heldHash = null;
    notifyRoute();
    return;
  }

  heldHash = previous;
  runViewTransition(showHash, plan);
}

function subscribeRoute(listener: () => void): () => void {
  if (routeListeners.size === 0) {
    shownHash = window.location.hash;
    window.addEventListener("hashchange", onRouteHashChange);
  }
  routeListeners.add(listener);
  return () => {
    routeListeners.delete(listener);
    if (routeListeners.size === 0) {
      window.removeEventListener("hashchange", onRouteHashChange);
      heldHash = null;
      shownHash = null;
    }
  };
}

function routeSnapshot(): string {
  return heldHash ?? shownHash ?? window.location.hash;
}

function subscribe(listener: () => void): () => void {
  window.addEventListener("hashchange", listener);
  return () => window.removeEventListener("hashchange", listener);
}

function snapshot(): string {
  return window.location.hash;
}

export function useRoute(): Route {
  const hash = useSyncExternalStore(subscribeRoute, routeSnapshot, routeSnapshot);
  return useMemo(() => parseRoute(hash), [hash]);
}

let lastRedirectedFrom: string | null = null;

export function normaliseHash(): void {
  const hash = window.location.hash;
  const target = redirectTarget(hash);
  if (!target) {
    lastRedirectedFrom = null;
    return;
  }

  if (hash === lastRedirectedFrom) {
    return;
  }

  lastRedirectedFrom = hash;
  replaceRoute(target);
  if (isLimitsLink(hash)) {
    openLimitsPanel();
  }
}

export function useCanonicalHash(): void {
  const hash = useSyncExternalStore(subscribe, snapshot, snapshot);
  useEffect(normaliseHash, [hash]);
}
