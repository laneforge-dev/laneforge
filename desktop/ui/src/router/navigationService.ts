import { createStore, useStore } from "../state/createStore";
import { formatRoute, parseRoute, type Route } from "./route";

interface NavigationState {
  entries: string[];
  index: number;
}

const fallback = "#/home";

const lastRouteKey = "laneforge.lastRoute";

export const navigationStore = createStore<NavigationState>({ entries: [currentHash()], index: 0 });

type NavigationKind = "push" | "replace" | "traverse";

let expectedHash: string | null = null;
let lastKind: NavigationKind = "push";

export function lastNavigationKind(): NavigationKind {
  return lastKind;
}

function currentHash(): string {
  return typeof window === "undefined" || window.location.hash === "" ? fallback : window.location.hash;
}

function setHash(hash: string, replace: boolean): void {
  if (window.location.hash === hash) {
    return;
  }

  expectedHash = hash;
  if (replace) {
    window.location.replace(hash);
  } else {
    window.location.hash = hash;
  }
}

function push(hash: string): void {
  lastKind = "push";
  navigationStore.set(({ entries, index }) =>
    entries[index] === hash ? { entries, index } : { entries: [...entries.slice(0, index + 1), hash], index: index + 1 }
  );
}

function traverseOrPush(hash: string): void {
  const { entries, index } = navigationStore.get();
  lastKind = "traverse";
  if (entries[index - 1] === hash) {
    navigationStore.set({ entries, index: index - 1 });
  } else if (entries[index + 1] === hash) {
    navigationStore.set({ entries, index: index + 1 });
  } else {
    push(hash);
  }
}

export function navigate(route: Route): void {
  const hash = formatRoute(route);
  push(hash);
  setHash(hash, false);
}

export function replaceRoute(route: Route): void {
  const hash = formatRoute(route);
  lastKind = "replace";
  navigationStore.set(({ entries, index }) => ({ entries: entries.map((entry, position) => (position === index ? hash : entry)), index }));
  setHash(hash, true);
}

export function goBack(): void {
  const { entries, index } = navigationStore.get();
  if (index > 0) {
    lastKind = "traverse";
    navigationStore.set({ entries, index: index - 1 });
    setHash(entries[index - 1], true);
  }
}

export function goForward(): void {
  const { entries, index } = navigationStore.get();
  if (index < entries.length - 1) {
    lastKind = "traverse";
    navigationStore.set({ entries, index: index + 1 });
    setHash(entries[index + 1], true);
  }
}

export function canGoBack(state: NavigationState = navigationStore.get()): boolean {
  return state.index > 0;
}

export function canGoForward(state: NavigationState = navigationStore.get()): boolean {
  return state.index < state.entries.length - 1;
}

export function resetNavigation(): void {
  expectedHash = null;
  navigationStore.set({ entries: [currentHash()], index: 0 });
}

function rememberRoute(): void {
  const { entries, index } = navigationStore.get();
  try {
    window.localStorage.setItem(lastRouteKey, entries[index]);
  } catch {
    return;
  }
}

function rememberedRoute(): string | null {
  try {
    return window.localStorage.getItem(lastRouteKey);
  } catch {
    return null;
  }
}

export function restoreLastRoute(): void {
  const remembered = rememberedRoute();
  if (window.location.hash === "" && remembered) {
    replaceRoute(parseRoute(remembered));
  }
}

export function startNavigation(): () => void {
  const onHashChange = () => {
    const hash = currentHash();
    if (hash === expectedHash) {
      expectedHash = null;
      return;
    }

    traverseOrPush(hash);
  };
  window.addEventListener("hashchange", onHashChange);
  const stopRemembering = navigationStore.subscribe(rememberRoute);
  rememberRoute();
  return () => {
    window.removeEventListener("hashchange", onHashChange);
    stopRemembering();
  };
}

export function useNavigation(): { canGoBack: boolean; canGoForward: boolean } {
  const state = useStore(navigationStore);
  return { canGoBack: canGoBack(state), canGoForward: canGoForward(state) };
}
