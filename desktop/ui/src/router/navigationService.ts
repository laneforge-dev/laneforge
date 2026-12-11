import { createStore, useStore } from "../state/createStore";
import { formatRoute, type Route } from "./route";

export interface NavigationState {
  entries: string[];
  index: number;
}

const fallback = "#/cockpit";

export const navigationStore = createStore<NavigationState>({ entries: [currentHash()], index: 0 });

let expectedHash: string | null = null;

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
  navigationStore.set(({ entries, index }) =>
    entries[index] === hash ? { entries, index } : { entries: [...entries.slice(0, index + 1), hash], index: index + 1 }
  );
}

export function navigate(route: Route): void {
  const hash = formatRoute(route);
  push(hash);
  setHash(hash, false);
}

export function replaceRoute(route: Route): void {
  const hash = formatRoute(route);
  navigationStore.set(({ entries, index }) => ({ entries: entries.map((entry, position) => (position === index ? hash : entry)), index }));
  setHash(hash, true);
}

export function goBack(): void {
  const { entries, index } = navigationStore.get();
  if (index > 0) {
    navigationStore.set({ entries, index: index - 1 });
    setHash(entries[index - 1], true);
  }
}

export function goForward(): void {
  const { entries, index } = navigationStore.get();
  if (index < entries.length - 1) {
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

export function startNavigation(): () => void {
  const onHashChange = () => {
    const hash = currentHash();
    if (hash === expectedHash) {
      expectedHash = null;
      return;
    }

    push(hash);
  };
  window.addEventListener("hashchange", onHashChange);
  return () => window.removeEventListener("hashchange", onHashChange);
}

export function useNavigation(): { canGoBack: boolean; canGoForward: boolean } {
  const state = useStore(navigationStore);
  return { canGoBack: canGoBack(state), canGoForward: canGoForward(state) };
}
