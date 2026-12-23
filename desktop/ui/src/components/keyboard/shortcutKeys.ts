import type { MessageKey } from "@/i18n";
import { appCommands, sequenceLeader, shortcutKeys, type AppCommandId, type AppShortcut } from "../../app/appCommands";
import { currentPlatform, keyParts, type Platform } from "../../lib/keys";

interface ShortcutEntry {
  labelKey: MessageKey;
  keys: string[];
  alternative?: string[];
  sequence?: boolean;
}

interface ShortcutGroup {
  titleKey: MessageKey;
  scopeKey?: MessageKey;
  items: ShortcutEntry[];
}

export const openOutputShortcut: AppShortcut = { key: "o" };
export const copyOutputPathShortcut: AppShortcut = { key: "c", alt: true };

export function comboKeys(shortcut: AppShortcut, platform: Platform = currentPlatform()): string[] {
  return shortcutKeys(shortcut, platform);
}

export interface KeyBinding {
  keys: string[];
  sequence: boolean;
}

export function commandKeys(id: AppCommandId, platform: Platform = currentPlatform()): KeyBinding | undefined {
  const command = appCommands[id];
  if (command.shortcut) {
    return { keys: comboKeys(command.shortcut, platform), sequence: false };
  }

  return command.sequence ? { keys: [sequenceLeader.toUpperCase(), command.sequence.toUpperCase()], sequence: true } : undefined;
}

function command(id: AppCommandId, labelKey: MessageKey, platform: Platform): ShortcutEntry {
  const shortcut = appCommands[id].shortcut;
  return { labelKey, keys: shortcut ? comboKeys(shortcut, platform) : [] };
}

function sequence(id: AppCommandId): ShortcutEntry {
  const { labelKey, sequence: key = "" } = appCommands[id];
  return { labelKey, keys: [sequenceLeader.toUpperCase(), key.toUpperCase()], sequence: true };
}

export function shortcutGroups(platform: Platform = currentPlatform()): ShortcutGroup[] {
  const mod = (key: string) => keyParts({ key, mod: true }, platform);
  const shift = (key: string) => keyParts({ key, shift: true }, platform);
  const shortcuts = appCommands.shortcuts.shortcut;
  return [
    {
      titleKey: "shortcuts.group.general",
      items: [
        command("command-menu", "shortcuts.openLauncher", platform),
        { labelKey: "shortcuts.show", keys: ["?"], alternative: shortcuts ? comboKeys(shortcuts, platform) : undefined },
        command("settings", "shortcuts.openSettings", platform),
        command("toggle-theme", "command.toggleTheme", platform),
        command("toggle-sidebar", "command.toggleSidebar", platform),
        command("toggle-pane", "command.togglePane", platform),
        { labelKey: "shortcuts.closeDialog", keys: ["Esc"] }
      ]
    },
    {
      titleKey: "shortcuts.group.goTo",
      items: [
        sequence("home"),
        sequence("tasks"),
        sequence("repositories"),
        sequence("limits"),
        sequence("settings"),
        command("go-back", "command.back", platform),
        command("go-forward", "command.forward", platform)
      ]
    },
    {
      titleKey: "shortcuts.group.create",
      items: [command("new-lane", "command.newLane", platform), command("add-repository", "command.addRepository", platform)]
    },
    {
      titleKey: "shortcuts.group.search",
      items: [
        { labelKey: "shortcuts.focusSearch", keys: mod("F") },
        { labelKey: "shortcuts.searchSettings", keys: ["/"] }
      ]
    },
    {
      titleKey: "shortcuts.group.home",
      scopeKey: "shortcuts.scope.home",
      items: [
        { labelKey: "shortcuts.nextLane", keys: ["J"] },
        { labelKey: "shortcuts.previousLane", keys: ["K"] },
        { labelKey: "shortcuts.focusLane", keys: mod("1–9") },
        { labelKey: "shortcuts.nextWaiting", keys: ["N"] },
        { labelKey: "shortcuts.searchList", keys: ["/"], alternative: mod("F") }
      ]
    },
    {
      titleKey: "shortcuts.group.requests",
      scopeKey: "shortcuts.scope.requests",
      items: [
        { labelKey: "shortcuts.allowOnce", keys: ["A"] },
        { labelKey: "shortcuts.allowForSession", keys: shift("A") },
        { labelKey: "shortcuts.deny", keys: ["D"] }
      ]
    },
    {
      titleKey: "shortcuts.group.tasks",
      scopeKey: "shortcuts.scope.tasks",
      items: [
        { labelKey: "shortcuts.newTask", keys: ["C"] },
        { labelKey: "shortcuts.importIssues", keys: ["I"] },
        { labelKey: "shortcuts.openArchive", keys: ["A"] },
        { labelKey: "shortcuts.openTrash", keys: ["X"] },
        { labelKey: "shortcuts.emptyTrash", keys: shift("⌫") }
      ]
    },
    {
      titleKey: "shortcuts.group.task",
      scopeKey: "shortcuts.scope.task",
      items: [
        { labelKey: "shortcuts.taskActions", keys: ["M"] },
        { labelKey: "shortcuts.copyTask", keys: ["Y"] },
        { labelKey: "shortcuts.startTaskLane", keys: ["L"] }
      ]
    },
    {
      titleKey: "shortcuts.group.lane",
      scopeKey: "shortcuts.scope.lane",
      items: [
        { labelKey: "shortcuts.sendPrompt", keys: mod("↵") },
        command("stop-agent", "command.stopAgent", platform),
        command("pick-model", "command.pickModel", platform),
        command("toggle-lane-view", "command.toggleLaneView", platform),
        command("expand-diff", "command.expandDiff", platform),
        command("commit-lane", "command.commitLane", platform),
        command("push-lane", "command.pushLane", platform),
        command("ship-lane", "command.shipLane", platform),
        command("ship-options", "command.shipOptions", platform),
        command("lane-actions", "command.laneActions", platform),
        command("open-lane-in-editor", "command.openLaneInEditor", platform)
      ]
    },
    {
      titleKey: "shortcuts.group.expandedDiff",
      scopeKey: "shortcuts.scope.expandedDiff",
      items: [
        { labelKey: "shortcuts.nextFile", keys: ["J"] },
        { labelKey: "shortcuts.previousFile", keys: ["K"] },
        { labelKey: "shortcuts.nextChange", keys: ["N"] },
        { labelKey: "shortcuts.previousChange", keys: ["P"] },
        { labelKey: "shortcuts.closeExpandedDiff", keys: ["Esc"] }
      ]
    },
    {
      titleKey: "shortcuts.group.outputs",
      scopeKey: "shortcuts.scope.outputs",
      items: [
        { labelKey: "agent.media.open", keys: comboKeys(openOutputShortcut, platform) },
        { labelKey: "agent.media.copyPath", keys: comboKeys(copyOutputPathShortcut, platform) }
      ]
    }
  ];
}
