const laneforgePreferenceKeys = {
  theme: "laneforge-mockup-theme",
  palette: "laneforge-mockup-palette",
  uiFont: "laneforge-mockup-ui-font",
  codeFont: "laneforge-mockup-code-font"
};

const laneforgePreferenceAttributes = {
  theme: "theme",
  palette: "palette",
  uiFont: "uiFont",
  codeFont: "codeFont"
};

const laneforgePreferenceDefaults = { theme: "", palette: "laneforge", uiFont: "system", codeFont: "jetbrains" };

const laneforgeThemes = [
  { id: "laneforge", label: "Laneforge", credit: "" },
  { id: "catppuccin-mocha", label: "Catppuccin Latte / Mocha", credit: "Catppuccin palette · MIT" },
  { id: "catppuccin-macchiato", label: "Catppuccin Latte / Macchiato", credit: "Catppuccin palette · MIT" },
  { id: "catppuccin-frappe", label: "Catppuccin Latte / Frappé", credit: "Catppuccin palette · MIT" },
  { id: "nord", label: "Nord", credit: "Nord palette by Arctic Ice Studio · MIT" },
  { id: "gruvbox", label: "Gruvbox", credit: "Gruvbox palette by Pavel Pertsev · MIT/X11" },
  { id: "tokyo-night", label: "Tokyo Night Day / Night", credit: "Tokyo Night palette by Folke Lemaitre · Apache-2.0" },
  { id: "solarized", label: "Solarized", credit: "Solarized palette by Ethan Schoonover · MIT" },
  { id: "rose-pine", label: "Rosé Pine Dawn / Main", credit: "Rosé Pine palette · MIT" }
];

const laneforgeUiFonts = [
  { id: "system", label: "System (SF Pro)" },
  { id: "inter", label: "Inter" },
  { id: "geist", label: "Geist" },
  { id: "jetbrains", label: "JetBrains Mono" }
];

const laneforgeCodeFonts = [
  { id: "jetbrains", label: "JetBrains Mono" },
  { id: "meslo", label: "MesloLGS NF" },
  { id: "geist-mono", label: "Geist Mono" },
  { id: "plex-mono", label: "IBM Plex Mono" },
  { id: "iosevka", label: "Iosevka (if installed)" },
  { id: "commit-mono", label: "Commit Mono" }
];

function readLaneforgePreferences() {
  const preferences = {};
  try {
    const legacyFont = localStorage.getItem("laneforge-mockup-font");
    if (legacyFont && !localStorage.getItem(laneforgePreferenceKeys.codeFont)) {
      if (legacyFont === "meslo" || legacyFont === "jetbrains") localStorage.setItem(laneforgePreferenceKeys.codeFont, legacyFont);
      localStorage.removeItem("laneforge-mockup-font");
    }
    Object.entries(laneforgePreferenceKeys).forEach(([key, storageKey]) => {
      preferences[key] = localStorage.getItem(storageKey) || laneforgePreferenceDefaults[key];
    });
  } catch {
    Object.assign(preferences, laneforgePreferenceDefaults);
  }
  return preferences;
}

function currentLaneforgePreferences() {
  const root = document.documentElement.dataset;
  return Object.fromEntries(Object.entries(laneforgePreferenceAttributes).map(([key, attribute]) => [key, root[attribute] || laneforgePreferenceDefaults[key]]));
}

function applyLaneforgePreferences(preferences) {
  const root = document.documentElement;
  Object.entries(laneforgePreferenceAttributes).forEach(([key, attribute]) => {
    if (!(key in preferences)) return;
    if (preferences[key]) root.dataset[attribute] = preferences[key];
    else delete root.dataset[attribute];
  });
  if (typeof updateThemeControls === "function" && typeof resolvedTheme === "function") updateThemeControls(resolvedTheme());
  document.dispatchEvent(new CustomEvent("laneforge-preferences-change", { detail: currentLaneforgePreferences() }));
}

function setLaneforgePreference(key, value) {
  try {
    if (value) localStorage.setItem(laneforgePreferenceKeys[key], value);
    else localStorage.removeItem(laneforgePreferenceKeys[key]);
  } catch {}
  applyLaneforgePreferences({ [key]: value });
  if (typeof syncPreviewPreferences === "function") syncPreviewPreferences();
}

applyLaneforgePreferences(readLaneforgePreferences());

window.addEventListener("message", (event) => {
  if (event.data?.type !== "laneforge-preferences") return;
  applyLaneforgePreferences(event.data);
});

window.addEventListener("storage", (event) => {
  if (Object.values(laneforgePreferenceKeys).includes(event.key)) applyLaneforgePreferences(readLaneforgePreferences());
});

if (window.parent !== window) {
  window.parent.postMessage({ type: "laneforge-preferences-ready" }, "*");
}
