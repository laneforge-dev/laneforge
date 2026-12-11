import { CircleDollarSign, CircleGauge, FolderGit2, Inbox, LayoutGrid, Settings, Zap } from "lucide-react";
import { commandShortcutLabel } from "../../app/appCommands";
import { useAttentionCount } from "../../features/pendingInputs/useAttentionCount";
import { isRepositoriesRoute, type Route } from "../../router/route";
import { navigate } from "../../router/useRoute";
import { handleSidebarKeyDown } from "../sidebarKeyboard";
import { RailLink } from "./RailLink";

interface AppRailProps {
  route: Route;
}

function isRepositoriesOverview(route: Route): boolean {
  return route.name === "repositories" && route.repositoryId === null;
}

export function AppRail({ route }: AppRailProps) {
  const attention = useAttentionCount();

  return (
    <nav
      aria-label="Main"
      onKeyDown={handleSidebarKeyDown}
      className="sticky top-0 flex h-full w-[var(--rail-width)] flex-none flex-col gap-1 overflow-x-hidden overflow-y-auto border-r border-line bg-[color-mix(in_srgb,var(--surface)_72%,var(--bg))] px-2.5 py-3.5 max-[720px]:w-[var(--rail-width-compact)] max-[720px]:items-center max-[720px]:px-1.5"
    >
      <div className="grid w-full min-w-0 max-w-full flex-none gap-0.5">
        <RailLink
          label="Cockpit"
          icon={LayoutGrid}
          active={route.name === "cockpit"}
          shortcut={commandShortcutLabel("cockpit")}
          onSelect={() => navigate({ name: "cockpit" })}
        />
        <RailLink
          label="Needs you"
          icon={Inbox}
          active={route.name === "needs-you"}
          count={attention}
          shortcut={commandShortcutLabel("needs-you")}
          onSelect={() => navigate({ name: "needs-you" })}
        />
        <RailLink
          label="Repositories"
          icon={FolderGit2}
          active={isRepositoriesOverview(route)}
          containsActive={isRepositoriesRoute(route) && !isRepositoriesOverview(route)}
          shortcut={commandShortcutLabel("repositories")}
          onSelect={() => navigate({ name: "repositories", repositoryId: null })}
        />
        <RailLink
          label="Costs"
          icon={CircleDollarSign}
          active={route.name === "costs"}
          shortcut={commandShortcutLabel("costs")}
          onSelect={() => navigate({ name: "costs" })}
        />
        <RailLink
          label="Optimization"
          icon={Zap}
          active={route.name === "optimization"}
          onSelect={() => navigate({ name: "optimization" })}
        />
        <RailLink label="Limits" icon={CircleGauge} active={route.name === "limits"} onSelect={() => navigate({ name: "limits" })} />
      </div>

      <div className="mt-auto grid flex-none gap-0.5 pt-2.5">
        <RailLink
          label="Settings"
          icon={Settings}
          active={route.name === "settings"}
          shortcut={commandShortcutLabel("settings")}
          onSelect={() => navigate({ name: "settings" })}
        />
      </div>
    </nav>
  );
}
