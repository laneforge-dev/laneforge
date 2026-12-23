import type { MessageKey } from "@/i18n";
import { currentPlatform, keyLabel, keyParts, type Platform } from "../lib/keys";

export type AppCommandId =
  | "home"
  | "tasks"
  | "repositories"
  | "limits"
  | "settings"
  | "new-lane"
  | "add-repository"
  | "scan-folder"
  | "import-sessions"
  | "command-menu"
  | "shortcuts"
  | "toggle-theme"
  | "toggle-sidebar"
  | "toggle-pane"
  | "toggle-overlap-nav"
  | "stop-agent"
  | "pick-model"
  | "toggle-lane-view"
  | "expand-diff"
  | "commit-lane"
  | "push-lane"
  | "ship-lane"
  | "ship-options"
  | "lane-actions"
  | "open-lane-in-editor"
  | "go-back"
  | "go-forward";

export interface AppShortcut {
  key: string;
  shift?: boolean;
  alt?: boolean;
}

interface AppCommand {
  id: AppCommandId;
  labelKey: MessageKey;
  shortcut?: AppShortcut;
  sequence?: string;
}

export const sequenceLeader = "g";

export const appCommands: Record<AppCommandId, AppCommand> = {
  home: { id: "home", labelKey: "rail.home", sequence: "h" },
  tasks: { id: "tasks", labelKey: "rail.tasks", sequence: "t" },
  repositories: { id: "repositories", labelKey: "rail.repositories", sequence: "r" },
  limits: { id: "limits", labelKey: "command.showLimits", sequence: "u" },
  settings: { id: "settings", labelKey: "rail.settings", shortcut: { key: "," }, sequence: "s" },
  "new-lane": { id: "new-lane", labelKey: "command.newLane", shortcut: { key: "n" } },
  "add-repository": { id: "add-repository", labelKey: "command.addRepository", shortcut: { key: "o", shift: true } },
  "scan-folder": { id: "scan-folder", labelKey: "command.scanFolder", shortcut: { key: "f", shift: true } },
  "import-sessions": { id: "import-sessions", labelKey: "command.importSessions", shortcut: { key: "i", shift: true } },
  "command-menu": { id: "command-menu", labelKey: "command.title", shortcut: { key: "k" } },
  shortcuts: { id: "shortcuts", labelKey: "shortcuts.title", shortcut: { key: "/" } },
  "toggle-theme": { id: "toggle-theme", labelKey: "command.toggleTheme", shortcut: { key: "t", shift: true } },
  "toggle-sidebar": { id: "toggle-sidebar", labelKey: "command.toggleSidebar", shortcut: { key: "s", alt: true } },
  "toggle-pane": { id: "toggle-pane", labelKey: "command.togglePane", shortcut: { key: "b", alt: true } },
  "toggle-overlap-nav": { id: "toggle-overlap-nav", labelKey: "command.toggleOverlapNav" },
  "stop-agent": { id: "stop-agent", labelKey: "command.stopAgent", shortcut: { key: "." } },
  "pick-model": { id: "pick-model", labelKey: "command.pickModel", shortcut: { key: "l", shift: true } },
  "toggle-lane-view": { id: "toggle-lane-view", labelKey: "command.toggleLaneView", shortcut: { key: "d", shift: true } },
  "expand-diff": { id: "expand-diff", labelKey: "command.expandDiff", shortcut: { key: "enter", shift: true } },
  "commit-lane": { id: "commit-lane", labelKey: "command.commitLane", shortcut: { key: "c", shift: true } },
  "push-lane": { id: "push-lane", labelKey: "command.pushLane", shortcut: { key: "p", shift: true } },
  "ship-lane": { id: "ship-lane", labelKey: "command.shipLane", shortcut: { key: "m", shift: true } },
  "ship-options": { id: "ship-options", labelKey: "command.shipOptions", shortcut: { key: "g", shift: true } },
  "lane-actions": { id: "lane-actions", labelKey: "command.laneActions", shortcut: { key: "a", shift: true } },
  "open-lane-in-editor": { id: "open-lane-in-editor", labelKey: "command.openLaneInEditor", shortcut: { key: "e", shift: true } },
  "go-back": { id: "go-back", labelKey: "command.back", shortcut: { key: "[" } },
  "go-forward": { id: "go-forward", labelKey: "command.forward", shortcut: { key: "]" } }
};

export function shortcutLabel(shortcut: AppShortcut | undefined, platform: Platform = currentPlatform()): string {
  if (!shortcut) {
    return "";
  }

  return keyLabel(shortcutCombo(shortcut), platform);
}

export function shortcutKeys(shortcut: AppShortcut, platform: Platform = currentPlatform()): string[] {
  return keyParts(shortcutCombo(shortcut), platform);
}

const keySymbols: Record<string, string> = { enter: "↵" };

function shortcutCombo(shortcut: AppShortcut) {
  return { key: keySymbols[shortcut.key] ?? shortcut.key.toUpperCase(), mod: true, shift: shortcut.shift, alt: shortcut.alt };
}

export function sequenceLabel(sequence: string | undefined): string {
  return sequence ? `${sequenceLeader.toUpperCase()} ${sequence.toUpperCase()}` : "";
}

export const nativeMenuCommands: ReadonlySet<AppCommandId> = new Set<AppCommandId>([
  "settings",
  "new-lane",
  "add-repository",
  "scan-folder",
  "import-sessions",
  "command-menu",
  "shortcuts",
  "toggle-theme",
  "toggle-sidebar",
  "toggle-pane",
  "stop-agent",
  "pick-model",
  "toggle-lane-view",
  "commit-lane",
  "push-lane",
  "ship-lane",
  "ship-options",
  "lane-actions",
  "open-lane-in-editor"
]);

const punctuationCodes: Record<string, string> = {
  ",": "Comma",
  ".": "Period",
  "/": "Slash",
  "[": "BracketLeft",
  "]": "BracketRight"
};

function isAsciiCharacter(key: string): boolean {
  return key.length === 1 && key >= " " && key <= "~";
}

export function matchesShortcut(event: KeyboardEvent, shortcut: AppShortcut): boolean {
  if (event.metaKey === event.ctrlKey) {
    return false;
  }

  const exactModifiers = Boolean(shortcut.shift) === event.shiftKey && Boolean(shortcut.alt) === event.altKey;
  const code = punctuationCodes[shortcut.key];
  if (!code) {
    const key = event.code.startsWith("Key") ? event.code.slice(3).toLowerCase() : event.key.toLowerCase();
    return exactModifiers && key === shortcut.key;
  }

  if (event.key === shortcut.key) {
    return exactModifiers || (!shortcut.shift && !shortcut.alt);
  }

  return exactModifiers && event.code === code && !isAsciiCharacter(event.key);
}

export function commandForShortcut(event: KeyboardEvent): AppCommandId | null {
  const match = Object.values(appCommands).find((command) => command.shortcut && matchesShortcut(event, command.shortcut));
  return match?.id ?? null;
}

export function commandForSequence(key: string): AppCommandId | null {
  const match = Object.values(appCommands).find((command) => command.sequence === key.toLowerCase());
  return match?.id ?? null;
}
