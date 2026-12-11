import { currentPlatform, keyLabel, type Platform } from "../lib/keys";

export type AppCommandId =
  | "cockpit"
  | "needs-you"
  | "repositories"
  | "costs"
  | "optimization"
  | "limits"
  | "settings"
  | "new-lane"
  | "add-repository"
  | "scan-folder"
  | "import-sessions"
  | "command-menu"
  | "toggle-sidebar"
  | "stop-agent"
  | "go-back"
  | "go-forward";

export interface AppShortcut {
  key: string;
  shift?: boolean;
  alt?: boolean;
}

export interface AppCommand {
  id: AppCommandId;
  label: string;
  shortcut?: AppShortcut;
}

export const appCommands: Record<AppCommandId, AppCommand> = {
  cockpit: { id: "cockpit", label: "Cockpit", shortcut: { key: "0" } },
  "needs-you": { id: "needs-you", label: "Needs you", shortcut: { key: "i" } },
  repositories: { id: "repositories", label: "Repositories", shortcut: { key: "r" } },
  costs: { id: "costs", label: "Costs", shortcut: { key: "c", shift: true } },
  optimization: { id: "optimization", label: "Optimization" },
  limits: { id: "limits", label: "Limits" },
  settings: { id: "settings", label: "Settings", shortcut: { key: "," } },
  "new-lane": { id: "new-lane", label: "New lane…", shortcut: { key: "n" } },
  "add-repository": { id: "add-repository", label: "Add repository", shortcut: { key: "o", shift: true } },
  "scan-folder": { id: "scan-folder", label: "Scan a folder for repositories…" },
  "import-sessions": { id: "import-sessions", label: "Import sessions…" },
  "command-menu": { id: "command-menu", label: "Command menu", shortcut: { key: "k" } },
  "toggle-sidebar": { id: "toggle-sidebar", label: "Toggle sidebar", shortcut: { key: "s", alt: true } },
  "stop-agent": { id: "stop-agent", label: "Stop agent", shortcut: { key: "." } },
  "go-back": { id: "go-back", label: "Back", shortcut: { key: "[" } },
  "go-forward": { id: "go-forward", label: "Forward", shortcut: { key: "]" } }
};

export function shortcutLabel(shortcut: AppShortcut | undefined, platform: Platform = currentPlatform()): string {
  if (!shortcut) {
    return "";
  }

  return keyLabel({ key: shortcut.key.toUpperCase(), mod: true, shift: shortcut.shift, alt: shortcut.alt }, platform);
}

export function commandShortcutLabel(id: AppCommandId): string {
  return shortcutLabel(appCommands[id].shortcut);
}

export function matchesShortcut(event: KeyboardEvent, shortcut: AppShortcut): boolean {
  if (!(event.metaKey || event.ctrlKey) || Boolean(shortcut.shift) !== event.shiftKey || Boolean(shortcut.alt) !== event.altKey) {
    return false;
  }

  const key = event.code.startsWith("Key") ? event.code.slice(3).toLowerCase() : event.key.toLowerCase();
  return key === shortcut.key;
}

export function commandForShortcut(event: KeyboardEvent): AppCommandId | null {
  const match = Object.values(appCommands).find((command) => command.shortcut && matchesShortcut(event, command.shortcut));
  return match?.id ?? null;
}
