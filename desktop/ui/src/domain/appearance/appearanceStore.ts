import { createStore } from "../../state/createStore";
import { accentProperties, accentPropertyNames, parseAccentColor } from "./accentColor";

export type ThemeMode = "light" | "dark" | "auto";

export interface Appearance {
  mode: ThemeMode;
  accent: string | null;
}

type ResolvedTheme = "light" | "dark";

const storageKey = "laneforge.appearance";

const themeModes: ThemeMode[] = ["light", "dark", "auto"];

export const defaultAppearance: Appearance = { mode: "auto", accent: null };

export const appearanceStore = createStore<Appearance>(readAppearance());

export const resolvedThemeStore = createStore<ResolvedTheme>(resolveTheme(appearanceStore.get().mode));

function readMode(value: unknown): ThemeMode {
  return themeModes.find((mode) => mode === value) ?? defaultAppearance.mode;
}

function readAccent(value: unknown): string | null {
  return typeof value === "string" ? parseAccentColor(value) : null;
}

export function readAppearance(): Appearance {
  try {
    const raw = window.localStorage.getItem(storageKey);
    const stored = raw ? (JSON.parse(raw) as Partial<Record<keyof Appearance, unknown>> | null) : null;
    return { mode: readMode(stored?.mode), accent: readAccent(stored?.accent) };
  } catch {
    return defaultAppearance;
  }
}

function systemPrefersDark(): boolean {
  return typeof window.matchMedia === "function" && window.matchMedia("(prefers-color-scheme: dark)").matches;
}

export function resolveTheme(mode: ThemeMode): ResolvedTheme {
  if (mode === "auto") {
    return systemPrefersDark() ? "dark" : "light";
  }

  return mode;
}

function setAttribute(name: string, value: string | null): void {
  if (value === null) {
    document.documentElement.removeAttribute(name);
  } else {
    document.documentElement.setAttribute(name, value);
  }
}

function applyAccent(accent: string | null): void {
  const style = document.documentElement.style;
  if (accent === null) {
    accentPropertyNames.forEach((name) => style.removeProperty(name));
    return;
  }

  Object.entries(accentProperties(accent)).forEach(([name, value]) => style.setProperty(name, value));
}

export const themeSwitchingAttribute = "data-theme-switching";

function switchThemeInOneFrame(): void {
  const root = document.documentElement;
  root.setAttribute(themeSwitchingAttribute, "");
  void getComputedStyle(root).color;
  const release = () => root.removeAttribute(themeSwitchingAttribute);
  if (typeof window.requestAnimationFrame === "function") {
    window.requestAnimationFrame(() => window.requestAnimationFrame(release));
  } else {
    window.setTimeout(release, 0);
  }
}

function applyAppearance(appearance: Appearance): void {
  const resolved = resolveTheme(appearance.mode);
  if (document.documentElement.getAttribute("data-resolved-theme") !== resolved && document.documentElement.hasAttribute("data-resolved-theme")) {
    switchThemeInOneFrame();
  }
  setAttribute("data-theme", appearance.mode === "auto" ? null : appearance.mode);
  setAttribute("data-resolved-theme", resolved);
  applyAccent(appearance.accent);
  if (resolvedThemeStore.get() !== resolved) {
    resolvedThemeStore.set(resolved);
  }
}

export function setAppearance(update: Partial<Appearance>): void {
  appearanceStore.set((current) => ({ ...current, ...update }));
  const next = appearanceStore.get();
  applyAppearance(next);
  try {
    window.localStorage.setItem(storageKey, JSON.stringify(next));
  } catch {
    return;
  }
}

export function toggleTheme(): void {
  setAppearance({ mode: resolvedThemeStore.get() === "dark" ? "light" : "dark" });
}

export function startAppearance(): () => void {
  applyAppearance(appearanceStore.get());
  const onStorage = (event: StorageEvent) => {
    if (event.key === storageKey) {
      appearanceStore.set(readAppearance());
      applyAppearance(appearanceStore.get());
    }
  };
  window.addEventListener("storage", onStorage);
  const media = typeof window.matchMedia === "function" ? window.matchMedia("(prefers-color-scheme: dark)") : null;
  const onSchemeChange = () => applyAppearance(appearanceStore.get());
  media?.addEventListener("change", onSchemeChange);
  return () => {
    window.removeEventListener("storage", onStorage);
    media?.removeEventListener("change", onSchemeChange);
  };
}
