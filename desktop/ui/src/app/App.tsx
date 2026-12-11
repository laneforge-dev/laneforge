import { listen } from "@tauri-apps/api/event";
import { useEffect } from "react";
import { Toaster } from "sonner";
import { isTauri } from "../api/hostConnection";
import { CommandMenu } from "../components/CommandMenu";
import { ReconnectOverlay, useReconnecting } from "../components/ReconnectOverlay";
import { WindowOverlay } from "../components/WindowOverlay";
import { busyTasksStore } from "../state/busyTask";
import { TooltipProvider } from "@/components/ui/tooltip";
import { AppRail } from "../components/shell/AppRail";
import { CockpitView } from "../features/cockpit/CockpitView";
import { ImportSessionsDialog } from "../features/repositories/ImportSessionsDialog";
import { InitializeGitDialog } from "../features/repositories/InitializeGitDialog";
import { NewLaneDialog } from "../features/repositories/NewLaneDialog";
import { ScanFolderDialog } from "../features/repositories/ScanFolderDialog";
import { NeedsYouView } from "../features/pendingInputs/NeedsYouView";
import { RepositoriesPage } from "../features/repositories/RepositoriesPage";
import { CostsView } from "../features/costs/CostsView";
import { OptimizationView } from "../features/optimization/OptimizationView";
import { UsageLimitsView } from "../features/usageLimits/UsageLimitsView";
import { SettingsView } from "../features/settings/SettingsView";
import { goBack, goForward, startNavigation } from "../router/navigationService";
import { useRoute } from "../router/useRoute";
import type { Route } from "../router/route";
import { useStore } from "../state/createStore";
import { uiStore } from "../state/stores";
import { resolvedThemeStore } from "../features/appearance/appearanceStore";
import { runMenuCommand, shortcutCommand } from "./menuCommands";
import "./App.css";

export function App() {
  const route = useRoute();
  const ui = useStore(uiStore);
  const theme = useStore(resolvedThemeStore);
  const reconnecting = useReconnecting();
  const busyTask = useStore(busyTasksStore)[0];

  useEffect(() => {
    if (isTauri()) {
      const unlisten = listen<string>("menu", (event) => runMenuCommand(event.payload));
      return () => void unlisten.then((stop) => stop());
    }

    const onKeyDown = (event: KeyboardEvent) => {
      const command = shortcutCommand(event);
      if (command) {
        event.preventDefault();
        runMenuCommand(command);
      }
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, []);

  useEffect(() => {
    const stop = startNavigation();
    const onKeyDown = (event: KeyboardEvent) => {
      if (isTauri() && (event.metaKey || event.ctrlKey) && (event.key === "[" || event.key === "]")) {
        event.preventDefault();
        runMenuCommand(event.key === "[" ? "go-back" : "go-forward");
      }
    };
    const onMouseUp = (event: MouseEvent) => {
      if (event.button === 3) {
        event.preventDefault();
        goBack();
      } else if (event.button === 4) {
        event.preventDefault();
        goForward();
      }
    };
    window.addEventListener("keydown", onKeyDown);
    window.addEventListener("mouseup", onMouseUp);
    return () => {
      stop();
      window.removeEventListener("keydown", onKeyDown);
      window.removeEventListener("mouseup", onMouseUp);
    };
  }, []);

  return (
    <TooltipProvider>
      <div className="app" inert={reconnecting || busyTask !== undefined}>
        {!ui.sidebarHidden && <AppRail route={route} />}
        <main className="app__main">{renderRoute(route)}</main>
        <NewLaneDialog />
        <ImportSessionsDialog />
        <ScanFolderDialog />
        <InitializeGitDialog />
        <CommandMenu />
        <Toaster theme={theme} position="bottom-right" toastOptions={{ className: "toast" }} />
      </div>
      {reconnecting ? <ReconnectOverlay /> : busyTask && <WindowOverlay title={busyTask.title} body={busyTask.body} />}
    </TooltipProvider>
  );
}

function renderRoute(route: Route) {
  switch (route.name) {
    case "needs-you":
      return <NeedsYouView />;
    case "cockpit":
      return <CockpitView />;
    case "session":
    case "repositories":
    case "lane":
    case "revision":
      return <RepositoriesPage route={route} />;
    case "costs":
      return <CostsView />;
    case "optimization":
      return <OptimizationView />;
    case "limits":
      return <UsageLimitsView />;
    case "settings":
      return <SettingsView />;
  }
}
