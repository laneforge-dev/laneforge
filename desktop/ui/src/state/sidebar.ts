import { createStore, useStore } from "./createStore";
import { sidebarCollapsedKey, uiStore } from "./stores";

const narrowWindowQuery = "(max-width: 999px)";

const paneCollapsedKey = "laneforge.paneCollapsed";

const overlapNavCollapsedKey = "laneforge.overlapNavCollapsed";

interface NarrowOverrides {
  railExpanded: boolean;
  paneShown: boolean;
}

const noOverrides: NarrowOverrides = { railExpanded: false, paneShown: false };

function narrowMedia(): MediaQueryList | null {
  return typeof window !== "undefined" && typeof window.matchMedia === "function" ? window.matchMedia(narrowWindowQuery) : null;
}

function readFlag(key: string): boolean {
  try {
    return typeof localStorage !== "undefined" && localStorage.getItem(key) === "true";
  } catch {
    return false;
  }
}

function writeFlag(key: string, value: boolean): void {
  try {
    localStorage.setItem(key, String(value));
  } catch {
    return;
  }
}

export const narrowWindowStore = createStore<boolean>(narrowMedia()?.matches ?? false);

export const narrowOverridesStore = createStore<NarrowOverrides>(noOverrides);

export const paneHiddenStore = createStore<boolean>(readFlag(paneCollapsedKey));

export const overlapNavHiddenStore = createStore<boolean>(readFlag(overlapNavCollapsedKey));

export function setNarrowWindow(narrow: boolean): void {
  if (narrowWindowStore.get() === narrow) {
    return;
  }

  narrowOverridesStore.set(noOverrides);
  narrowWindowStore.set(narrow);
}

export function resetSidebars({ narrow }: { narrow: boolean }): void {
  narrowWindowStore.set(narrow);
  narrowOverridesStore.set(noOverrides);
  paneHiddenStore.set(false);
  overlapNavHiddenStore.set(false);
}

export function startNarrowWindow(): () => void {
  const media = narrowMedia();
  if (!media) {
    return () => undefined;
  }

  const onChange = () => setNarrowWindow(media.matches);
  onChange();
  media.addEventListener("change", onChange);
  return () => media.removeEventListener("change", onChange);
}

export function toggleSidebar(): void {
  if (narrowWindowStore.get()) {
    narrowOverridesStore.set((current) => ({ ...current, railExpanded: !current.railExpanded }));
    return;
  }

  uiStore.set((current) => ({ ...current, sidebarHidden: !current.sidebarHidden }));
  writeFlag(sidebarCollapsedKey, uiStore.get().sidebarHidden);
}

export function togglePane(): void {
  if (narrowWindowStore.get()) {
    narrowOverridesStore.set((current) => ({ ...current, paneShown: !current.paneShown }));
    return;
  }

  paneHiddenStore.set((hidden) => !hidden);
  writeFlag(paneCollapsedKey, paneHiddenStore.get());
}

export function hideNarrowPane(): void {
  narrowOverridesStore.set((current) => (current.paneShown ? { ...current, paneShown: false } : current));
}

export function expandPane(): void {
  if (narrowWindowStore.get()) {
    narrowOverridesStore.set((current) => (current.paneShown ? current : { ...current, paneShown: true }));
    return;
  }

  if (paneHiddenStore.get()) {
    paneHiddenStore.set(false);
    writeFlag(paneCollapsedKey, false);
  }
}

export function setOverlapNavHidden(hidden: boolean): void {
  if (overlapNavHiddenStore.get() === hidden) {
    return;
  }

  overlapNavHiddenStore.set(hidden);
  writeFlag(overlapNavCollapsedKey, hidden);
}

export function useRailCollapsed(): boolean {
  const narrow = useStore(narrowWindowStore);
  const overrides = useStore(narrowOverridesStore);
  const hidden = useStore(uiStore).sidebarHidden;
  return narrow ? !overrides.railExpanded : hidden;
}

export function usePaneHidden(): boolean {
  const narrow = useStore(narrowWindowStore);
  const overrides = useStore(narrowOverridesStore);
  const hidden = useStore(paneHiddenStore);
  return narrow ? !overrides.paneShown : hidden;
}
