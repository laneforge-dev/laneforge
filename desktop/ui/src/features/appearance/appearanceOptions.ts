export type ThemeMode = "light" | "dark" | "auto";

export type Palette =
  | "laneforge"
  | "catppuccin-mocha"
  | "catppuccin-macchiato"
  | "catppuccin-frappe"
  | "nord"
  | "gruvbox"
  | "tokyo-night"
  | "solarized"
  | "rose-pine";

export type UiFont = "system" | "inter" | "geist" | "jetbrains";

export type CodeFont = "jetbrains" | "meslo" | "geist-mono" | "plex-mono" | "iosevka" | "commit-mono";

export interface AppearanceOption<T extends string> {
  id: T;
  label: string;
  credit?: string;
}

export const palettes: AppearanceOption<Palette>[] = [
  { id: "laneforge", label: "Laneforge" },
  { id: "catppuccin-mocha", label: "Catppuccin Latte / Mocha", credit: "Catppuccin palette · MIT" },
  { id: "catppuccin-macchiato", label: "Catppuccin Latte / Macchiato", credit: "Catppuccin palette · MIT" },
  { id: "catppuccin-frappe", label: "Catppuccin Latte / Frappé", credit: "Catppuccin palette · MIT" },
  { id: "nord", label: "Nord", credit: "Nord palette by Arctic Ice Studio · MIT" },
  { id: "gruvbox", label: "Gruvbox", credit: "Gruvbox palette by Pavel Pertsev · MIT/X11" },
  { id: "tokyo-night", label: "Tokyo Night Day / Night", credit: "Tokyo Night palette by Folke Lemaitre · Apache-2.0" },
  { id: "solarized", label: "Solarized", credit: "Solarized palette by Ethan Schoonover · MIT" },
  { id: "rose-pine", label: "Rosé Pine Dawn / Main", credit: "Rosé Pine palette · MIT" }
];

export const uiFonts: AppearanceOption<UiFont>[] = [
  { id: "system", label: "System" },
  { id: "inter", label: "Inter" },
  { id: "geist", label: "Geist" },
  { id: "jetbrains", label: "JetBrains Mono" }
];

export const codeFonts: AppearanceOption<CodeFont>[] = [
  { id: "jetbrains", label: "JetBrains Mono" },
  { id: "meslo", label: "MesloLGS NF" },
  { id: "geist-mono", label: "Geist Mono" },
  { id: "plex-mono", label: "IBM Plex Mono" },
  { id: "iosevka", label: "Iosevka (if installed)" },
  { id: "commit-mono", label: "Commit Mono" }
];

export const themeModes: AppearanceOption<ThemeMode>[] = [
  { id: "light", label: "Light" },
  { id: "dark", label: "Dark" },
  { id: "auto", label: "Auto" }
];
