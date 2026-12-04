import { createStore } from "../../state/createStore";
import { codeFonts, palettes, themeModes, uiFonts, type AppearanceOption, type CodeFont, type Palette, type ThemeMode, type UiFont } from "./appearanceOptions";

export interface Appearance {
  mode: ThemeMode;
  palette: Palette;
  uiFont: UiFont;
  codeFont: CodeFont;
}

export type ResolvedTheme = "light" | "dark";

const storageKey = "laneforge.appearance";

export const defaultAppearance: Appearance = { mode: "auto", palette: "laneforge", uiFont: "system", codeFont: "jetbrains" };

export const appearanceStore = createStore<Appearance>(readAppearance());

export const resolvedThemeStore = createStore<ResolvedTheme>(resolveTheme(appearanceStore.get().mode));

function pick<T extends string>(options: AppearanceOption<T>[], value: unknown, fallback: T): T {
  return options.find((option) => option.id === value)?.id ?? fallback;
}

export function readAppearance(): Appearance {
  try {
    const raw = window.localStorage.getItem(storageKey);
    const stored = raw ? (JSON.parse(raw) as Partial<Record<keyof Appearance, unknown>>) : {};
    return {
      mode: pick(themeModes, stored.mode, defaultAppearance.mode),
      palette: pick(palettes, stored.palette, defaultAppearance.palette),
      uiFont: pick(uiFonts, stored.uiFont, defaultAppearance.uiFont),
      codeFont: pick(codeFonts, stored.codeFont, defaultAppearance.codeFont)
    };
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

export function applyAppearance(appearance: Appearance): void {
  const resolved = resolveTheme(appearance.mode);
  setAttribute("data-theme", appearance.mode === "auto" ? null : appearance.mode);
  setAttribute("data-resolved-theme", resolved);
  setAttribute("data-palette", appearance.palette === "laneforge" ? null : appearance.palette);
  setAttribute("data-ui-font", appearance.uiFont === "system" ? null : appearance.uiFont);
  setAttribute("data-code-font", appearance.codeFont);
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
