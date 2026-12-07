import { listen } from "@tauri-apps/api/event";
import { useEffect } from "react";
import { Toaster } from "sonner";
import { isTauri } from "../api/hostConnection";
import { CommandMenu } from "../components/CommandMenu";
import { TooltipProvider } from "@/components/ui/tooltip";
import { AppRail } from "../components/shell/AppRail";
import { AgentView } from "../features/agent/AgentView";
import { AgentsView } from "../features/agents/AgentsView";
import { CockpitView } from "../features/cockpit/CockpitView";
import { NewAgentDialog } from "../features/agents/NewAgentDialog";
import { DiffView } from "../features/diff/DiffView";
import { RevisionDiffView } from "../features/diff/RevisionDiffView";
import { NeedsYouView } from "../features/pendingInputs/NeedsYouView";
import { RadarView } from "../features/radar/RadarView";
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
      <div className="app">
        {!ui.sidebarHidden && <AppRail route={route} />}
        <main className="app__main">{renderRoute(route)}</main>
        <NewAgentDialog />
        <CommandMenu />
        <Toaster theme={theme} position="bottom-right" toastOptions={{ className: "toast" }} />
      </div>
    </TooltipProvider>
  );
}

function renderRoute(route: Route) {
  switch (route.name) {
    case "needs-you":
      return <NeedsYouView />;
    case "cockpit":
      return <CockpitView />;
    case "agents":
      return <AgentsView />;
    case "agent":
      return <AgentView key={route.id} id={route.id} focusSequence={route.event ?? null} />;
    case "radar":
      return <RadarView repositoryId={route.repositoryId} />;
    case "diff":
      return <DiffView repositoryId={route.repositoryId} laneId={route.laneId} path={route.path} />;
    case "revision":
      return (
        <RevisionDiffView
          repositoryId={route.repositoryId}
          laneId={route.laneId}
          kind={route.kind}
          sha={route.sha}
          path={route.path}
        />
      );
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
