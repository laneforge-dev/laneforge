import { ArrowLeft, ArrowRight, Command, Keyboard, PanelLeftClose, PanelLeftOpen } from "lucide-react";
import { t } from "@/i18n";
import { isTauri } from "../../api/hostConnection";
import { goBack, goForward, useNavigation } from "../../router/navigationService";
import { currentPlatform, type Platform } from "../../lib/keys";
import { setShortcutsDialogOpen } from "../../state/shortcutsDialog";
import { uiStore } from "../../state/stores";
import { HeaderAction } from "../HeaderAction";
import { commandKeys } from "../keyboard/shortcutKeys";
import { ThemeToggle } from "./ThemeToggle";
import { useFullScreen } from "./useFullScreen";
import { WindowControls } from "./WindowControls";

interface AppTopbarProps {
  railCollapsed: boolean;
  onToggleRail: () => void;
  platform?: Platform;
  nativeWindow?: boolean;
}

const macTrafficLightsInset = "pl-[78px]";

function openCommandMenu(): void {
  uiStore.set((current) => ({ ...current, commandMenuOpen: true }));
}

export function AppTopbar({ railCollapsed, onToggleRail, platform = currentPlatform(), nativeWindow = isTauri() }: AppTopbarProps) {
  const ownWindowControls = nativeWindow && platform === "windows";
  const macWindow = nativeWindow && platform === "mac";
  const fullScreen = useFullScreen(macWindow);
  const navigation = useNavigation();
  return (
    <header
      data-tauri-drag-region
      data-slot="app-topbar"
      className={`flex h-[var(--app-topbar-height)] flex-none select-none items-center gap-3 ${macWindow && !fullScreen ? macTrafficLightsInset : "pl-2.5"} ${ownWindowControls ? "pr-0" : "pr-2.5"}`}
    >
      <div data-tauri-drag-region className="flex h-full flex-none items-center">
        <HeaderAction
          label={t(railCollapsed ? "rail.expand" : "rail.collapse")}
          icon={railCollapsed ? <PanelLeftOpen strokeWidth={1.8} aria-hidden="true" /> : <PanelLeftClose strokeWidth={1.8} aria-hidden="true" />}
          keys={commandKeys("toggle-sidebar")?.keys}
          size="icon-sm"
          className="size-8"
          aria-expanded={!railCollapsed}
          data-rail-toggle=""
          onClick={onToggleRail}
        />
        <HeaderAction
          label={t("command.back")}
          icon={<ArrowLeft strokeWidth={1.8} aria-hidden="true" />}
          keys={commandKeys("go-back")?.keys}
          size="icon-sm"
          className="ml-1 size-8"
          disabled={!navigation.canGoBack}
          onClick={goBack}
        />
        <HeaderAction
          label={t("command.forward")}
          icon={<ArrowRight strokeWidth={1.8} aria-hidden="true" />}
          keys={commandKeys("go-forward")?.keys}
          size="icon-sm"
          className="size-8"
          disabled={!navigation.canGoForward}
          onClick={goForward}
        />
      </div>
      <div data-tauri-drag-region className="h-full min-w-0 flex-1" />
      <div data-tauri-drag-region className="flex h-full flex-none items-center gap-1">
        <HeaderAction
          label={t("topbar.search")}
          icon={<Command strokeWidth={1.8} aria-hidden="true" />}
          keys={commandKeys("command-menu")?.keys}
          size="icon-sm"
          className="size-8"
          data-command-search=""
          onClick={openCommandMenu}
        />
        <HeaderAction
          label={t("cockpit.shortcuts.title")}
          icon={<Keyboard strokeWidth={1.8} aria-hidden="true" />}
          keys={commandKeys("shortcuts")?.keys}
          size="icon-sm"
          className="size-8"
          onClick={() => setShortcutsDialogOpen(true)}
        />
        <ThemeToggle />
        {ownWindowControls && <WindowControls />}
      </div>
    </header>
  );
}
