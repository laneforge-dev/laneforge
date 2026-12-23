import { newTaskStore } from "../domain/tasks/newTask";
import { listen } from "@tauri-apps/api/event";
import { lazy, Suspense, useEffect, useRef, useState } from "react";
import { toast } from "sonner";
import { t } from "@/i18n";
import { isTauri } from "../api/hostConnection";
import { ReconnectOverlay, reconnectOverlayDelayMs, useReconnecting } from "../components/shell/ReconnectOverlay";
import { WindowOverlay } from "../components/shell/WindowOverlay";
import { busyTasksStore } from "../state/busyTask";
import { inertOutside } from "../lib/inertOutside";
import { noteKeyboardCommand } from "../lib/inputModality";
import { TooltipProvider } from "@/components/ui/tooltip";
import { Toaster } from "@/components/ui/toaster";
import { AppRail } from "../components/shell/AppRail";
import { AppTopbar } from "../components/shell/AppTopbar";
import { PageSkeleton } from "../components/shell/PageSkeleton";
import { SequenceHint } from "../components/shell/SequenceHint";
import { formatElapsed } from "../components/shell/ConnectionParts";
import { startNavigation } from "../router/navigationService";
import { useCanonicalHash, useRoute } from "../router/useRoute";
import { usePageHeadingFocus } from "../components/shell/pageHeading";
import type { Route } from "../router/route";
import { useStore, useStoreSelector } from "../state/createStore";
import { uiStore } from "../state/stores";
import { resolvedThemeStore } from "../domain/appearance/appearanceStore";
import { runMenuCommand } from "./menuCommands";
import { startNarrowWindow, toggleSidebar, useRailCollapsed } from "../state/sidebar";
import { useGlobalShortcuts } from "./globalShortcuts";
import { whenIdle } from "../lib/preloadableLazy";
import { preloadDiffEditors } from "../features/diff/diffEditors";
import { useEnterWithoutViewTransition } from "../lib/motion";
import { PageTransition } from "@/components/motion";
import { routeSection } from "../router/routeTransition";
import { HomePage, preloadMainPages, RepositoriesRoute, SettingsView, TasksPage } from "./mainPages";
import { renameLaneStore } from "../domain/lanes/renameLane";
import { resolveRequestStore } from "../domain/laneGit/resolveRequest";
import "./App.css";

const CommandMenu = lazy(() => import("../components/shell/CommandMenu").then((module) => ({ default: module.CommandMenu })));
const ShortcutsDialog = lazy(() => import("../components/keyboard/ShortcutsDialog").then((module) => ({ default: module.ShortcutsDialog })));
import { FolderPathDialog } from "../components/shell/FolderPathDialog";

const AppDialogs = lazy(() => import("./AppDialogs").then((module) => ({ default: module.AppDialogs })));

export function App() {
  const route = useRoute();
  const sidebarHidden = useRailCollapsed();
  const theme = useStore(resolvedThemeStore);
  const reconnecting = useReconnecting();
  const busyTasks = useStore(busyTasksStore);
  const busyTask = busyTasks[0];
  const windowBlocked = reconnecting || busyTask !== undefined;
  const renameRequested = useStoreSelector(renameLaneStore, (request) => request !== null);
  const resolveRequested = useStoreSelector(resolveRequestStore, (request) => request !== null);
  const newTaskRequested = useStoreSelector(newTaskStore, (request) => request !== null);
  const dialogRequested = useStoreSelector(uiStore, (ui) => ui.newLane !== null || ui.importSessions !== null || ui.scanFolder !== null || ui.initializeGit !== null) || renameRequested || resolveRequested || newTaskRequested;
  const [dialogsRequested, setDialogsRequested] = useState(false);
  if (dialogRequested && !dialogsRequested) {
    setDialogsRequested(true);
  }

  const main = useRef<HTMLElement>(null);
  useEnterWithoutViewTransition(main, routeSection(route), "fade", "fast");
  const sequencePending = useGlobalShortcuts();
  useCanonicalHash();
  usePageHeadingFocus(JSON.stringify(route));
  useReconnectedToast(reconnecting);
  useInertPortals(windowBlocked);

  useEffect(() => {
    if (isTauri()) {
      const unlisten = listen<string>("menu", (event) => {
        noteKeyboardCommand();
        runMenuCommand(event.payload);
      });
      return () => void unlisten.then((stop) => stop());
    }
  }, []);

  useEffect(startNarrowWindow, []);

  useEffect(() => whenIdle(preloadMainPages), []);

  useEffect(() => whenIdle(preloadDiffEditors), []);

  useEffect(() => {
    const stop = startNavigation();
    const onMouseUp = (event: MouseEvent) => {
      if (event.button === 3 || event.button === 4) {
        event.preventDefault();
        runMenuCommand(event.button === 3 ? "go-back" : "go-forward");
      }
    };
    window.addEventListener("mouseup", onMouseUp);
    return () => {
      stop();
      window.removeEventListener("mouseup", onMouseUp);
    };
  }, []);

  return (
    <TooltipProvider>
      <div className="app" inert={windowBlocked}>
        <AppTopbar railCollapsed={sidebarHidden} onToggleRail={toggleSidebar} />
        <div className="app__body">
          <AppRail route={route} collapsed={sidebarHidden} />
          <main ref={main} className="app__main">
            <PageTransition className="app__page">
              <Suspense fallback={<PageSkeleton />}>{renderRoute(route)}</Suspense>
            </PageTransition>
          </main>
        </div>
        {dialogsRequested && (
          <Suspense fallback={null}>
            <AppDialogs />
          </Suspense>
        )}
        <Suspense fallback={null}>
          <CommandMenu />
          <ShortcutsDialog />
        </Suspense>
        {sequencePending && <SequenceHint />}
        <FolderPathDialog />
        <Toaster
          theme={theme}
          closeButtonAriaLabel={t("common.dismiss")}
        />
      </div>
      {reconnecting ? (
        <ReconnectOverlay />
      ) : (
        busyTask && <WindowOverlay title={busyTask.title} body={busyTask.body} others={busyTasks.slice(1).map((task) => task.title)} />
      )}
    </TooltipProvider>
  );
}

function useInertPortals(active: boolean): void {
  useEffect(() => {
    const root = document.getElementById("root");
    return active && root ? inertOutside(root) : undefined;
  }, [active]);
}

function useReconnectedToast(reconnecting: boolean) {
  const since = useRef<number | null>(null);

  useEffect(() => {
    if (reconnecting) {
      since.current = Date.now() - reconnectOverlayDelayMs;
      return;
    }

    if (since.current !== null) {
      toast.success(t("host.reconnected"), { id: "reconnected", description: t("host.offlineFor", { time: formatElapsed(Date.now() - since.current) }) });
      since.current = null;
    }
  }, [reconnecting]);
}

function renderRoute(route: Route) {
  switch (route.name) {
    case "home":
      return <HomePage />;
    case "tasks":
      return <TasksPage taskId={null} removed={route.removed ?? null} />;
    case "task":
      return <TasksPage taskId={route.taskId} removed={null} />;
    case "session":
    case "repositories":
    case "lane":
    case "revision":
      return <RepositoriesRoute route={route} />;
    case "settings":
      return <SettingsView />;
  }
}
