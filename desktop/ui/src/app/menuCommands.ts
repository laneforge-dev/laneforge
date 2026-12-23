import { goBack, goForward } from "../router/navigationService";
import { navigate } from "../router/useRoute";
import type { Route } from "../router/route";
import { uiStore } from "../state/stores";
import { setShortcutsDialogOpen, shortcutsDialogStore } from "../state/shortcutsDialog";
import { toggleTheme } from "../domain/appearance/appearanceStore";
import { addRepositoryFromPicker } from "../domain/repositories/addRepository";
import { openNewLane } from "../domain/lanes/newLane";
import { togglePane, toggleSidebar } from "../state/sidebar";
import { openImportSessions } from "../domain/repositories/importSessions";
import { scanFolderFromPicker } from "../domain/repositories/scanFolder";
import { commandForShortcut } from "./appCommands";
import { modalOpen, windowBlocked } from "../lib/overlays";
import { forwardSubmitShortcut } from "./submitShortcut";
import { openActiveModelPicker } from "../components/agents/modelPickerShortcut";
import { toggleLimitsPanel } from "../state/limitsPanel";

const pageCommands: Record<string, Route> = {
  home: { name: "home" },
  cockpit: { name: "home" },
  "needs-you": { name: "home", filter: "needs-you" },
  tasks: { name: "tasks" },
  repositories: { name: "repositories", repositoryId: null },
  settings: { name: "settings" }
};

const passThroughCommands = new Set(["toggle-theme", "send-prompt", "stop-agent", "pick-model"]);

function setCommandMenuOpen(open: boolean): void {
  uiStore.set((current) => (current.commandMenuOpen === open ? current : { ...current, commandMenuOpen: open }));
}

function closeAppOverlays(): void {
  setCommandMenuOpen(false);
  setShortcutsDialogOpen(false);
}

function toggleAppOverlay(command: "command-menu" | "shortcuts"): void {
  const open = command === "command-menu" ? uiStore.get().commandMenuOpen : shortcutsDialogStore.get();
  if (open) {
    closeAppOverlays();
    return;
  }

  if (modalOpen()) {
    return;
  }

  closeAppOverlays();
  if (command === "command-menu") {
    setCommandMenuOpen(true);
  } else {
    setShortcutsDialogOpen(true);
  }
}

export function runMenuCommand(command: string): void {
  if (windowBlocked()) {
    return;
  }

  if (command === "command-menu" || command === "shortcuts") {
    toggleAppOverlay(command);
    return;
  }

  if (!passThroughCommands.has(command)) {
    if (modalOpen()) {
      return;
    }
    closeAppOverlays();
  }

  const page = pageCommands[command];
  if (page) {
    navigate(page);
    return;
  }

  switch (command) {
    case "new-lane":
      openNewLane();
      break;
    case "add-repository":
      void addRepositoryFromPicker();
      break;
    case "scan-folder":
      void scanFolderFromPicker();
      break;
    case "import-sessions":
      openImportSessions();
      break;
    case "send-prompt":
      forwardSubmitShortcut();
      break;
    case "toggle-theme":
      toggleTheme();
      break;
    case "pick-model":
      openActiveModelPicker();
      break;
    case "go-back":
      goBack();
      break;
    case "go-forward":
      goForward();
      break;
    case "toggle-sidebar":
      toggleSidebar();
      break;
    case "toggle-pane":
      togglePane();
      break;
    case "limits":
      toggleLimitsPanel();
      break;
    default:
      window.dispatchEvent(new CustomEvent("laneforge:menu", { detail: command }));
  }
}

export function shortcutCommand(event: KeyboardEvent): string | null {
  return commandForShortcut(event);
}
