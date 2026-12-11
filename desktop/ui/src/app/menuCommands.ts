import { goBack, goForward } from "../router/navigationService";
import { navigate } from "../router/useRoute";
import { uiStore } from "../state/stores";
import { addRepositoryFromPicker } from "../features/settings/addRepository";
import { openNewLane } from "../features/repositories/newLane";
import { openImportSessions } from "../features/repositories/importSessions";
import { scanFolderFromPicker } from "../features/repositories/scanFolder";
import { commandForShortcut } from "./appCommands";

export function runMenuCommand(command: string): void {
  switch (command) {
    case "cockpit":
      navigate({ name: "cockpit" });
      break;
    case "settings":
      navigate({ name: "settings" });
      break;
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
    case "needs-you":
      navigate({ name: "needs-you" });
      break;
    case "costs":
      navigate({ name: "costs" });
      break;
    case "optimization":
      navigate({ name: "optimization" });
      break;
    case "limits":
      navigate({ name: "limits" });
      break;
    case "repositories":
      navigate({ name: "repositories", repositoryId: null });
      break;
    case "command-menu":
      uiStore.set((current) => ({ ...current, commandMenuOpen: true }));
      break;
    case "go-back":
      goBack();
      break;
    case "go-forward":
      goForward();
      break;
    case "toggle-sidebar":
      uiStore.set((current) => ({ ...current, sidebarHidden: !current.sidebarHidden }));
      break;
    default:
      window.dispatchEvent(new CustomEvent("laneforge:menu", { detail: command }));
  }
}

export function shortcutCommand(event: KeyboardEvent): string | null {
  return commandForShortcut(event);
}
