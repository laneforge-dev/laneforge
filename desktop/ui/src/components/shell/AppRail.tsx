import { FolderGit2, House, Kanban, Settings } from "lucide-react";
import { useEffect, useRef } from "react";
import { t } from "@/i18n";
import type { AttentionCount } from "../../domain/pendingInputs/attentionItems";
import { useAttentionCount } from "../../domain/pendingInputs/attentionStore";
import { isRepositoriesRoute, type Route } from "../../router/route";
import { navigate } from "../../router/useRoute";
import { requestPageHeadingFocus } from "./pageHeading";
import { focusWithoutRing } from "../../lib/inputModality";
import { handleSidebarKeyDown } from "./sidebarKeyboard";
import { RailLimitsMeter } from "./RailLimitsMeter";
import { RailLink } from "./RailLink";
import { SlidingIndicator, SlidingIndicatorScope, useSlidingIndicator } from "@/components/motion";
import { commandKeys } from "../keyboard/shortcutKeys";

interface AppRailProps {
  route: Route;
  collapsed?: boolean;
}

function isRepositoriesOverview(route: Route): boolean {
  return route.name === "repositories" && route.repositoryId === null;
}

function useFocusFollowsRoute(route: Route) {
  const rail = useRef<HTMLElement>(null);
  const routeKey = JSON.stringify(route);

  useEffect(() => {
    const element = rail.current;
    const focused = document.activeElement;
    if (!element || !(focused instanceof HTMLElement) || !element.contains(focused) || focused.hasAttribute("aria-current")) {
      return;
    }

    const current = element.querySelector<HTMLElement>("[aria-current]");
    if (current) {
      focusWithoutRing(current);
    } else {
      focused.blur();
    }
  }, [routeKey]);

  return rail;
}

function attentionHint(attention: AttentionCount): string | undefined {
  if (attention.lanes === 0) {
    return undefined;
  }

  const parts = [
    attention.decisions > 0 ? t("home.attention.decisions", { count: attention.decisions }) : null,
    attention.conflicts > 0 ? t("home.attention.conflicts", { count: attention.conflicts }) : null
  ].filter(Boolean);
  return t("rail.attentionHint", { count: attention.lanes, parts: parts.join(", ") });
}

function go(route: Route): void {
  navigate(route);
  requestPageHeadingFocus();
}

export function AppRail({ route, collapsed = false }: AppRailProps) {
  const attention = useAttentionCount();
  const rail = useFocusFollowsRoute(route);
  const indicator = useSlidingIndicator(rail, { activeSelector: "[aria-current]", selectionAttribute: "aria-current" });

  return (
    <nav
      ref={rail}
      aria-label={t("rail.main")}
      data-collapsed={collapsed}
      onKeyDown={handleSidebarKeyDown}
      className="group/rail sticky top-0 flex h-full w-[var(--rail-width)] flex-none flex-col gap-1 overflow-x-hidden overflow-y-auto px-2.5 pt-1 pb-3 max-[720px]:w-[var(--rail-width-compact)] max-[720px]:items-center max-[720px]:px-1.5 transition-[width] duration-slow data-[collapsed=true]:w-[var(--rail-width-compact)] data-[collapsed=true]:px-[9.5px]"
    >
      <SlidingIndicator state={indicator} variant="pill" className="rounded-lg bg-raised" />
      <SlidingIndicator state={indicator} variant="edge-bar" />
      <SlidingIndicatorScope>
        <div className="grid w-full min-w-0 max-w-full flex-none gap-0.5">
          <RailLink
            label={t("rail.home")}
            icon={House}
            active={route.name === "home"}
            count={attention.lanes}
            countHint={attentionHint(attention)}
            shortcut={commandKeys("home")}
            onSelect={() => go({ name: "home" })}
          />
          <RailLink
            label={t("rail.tasks")}
            icon={Kanban}
            active={route.name === "tasks"}
            containsActive={route.name === "task"}
            shortcut={commandKeys("tasks")}
            onSelect={() => go({ name: "tasks" })}
          />
          <RailLink
            label={t("rail.repositories")}
            icon={FolderGit2}
            active={isRepositoriesOverview(route)}
            containsActive={isRepositoriesRoute(route) && !isRepositoriesOverview(route)}
            shortcut={commandKeys("repositories")}
            onSelect={() => go({ name: "repositories", repositoryId: null })}
          />
        </div>

        <div className="mt-auto grid flex-none gap-0.5 pt-2.5">
          <RailLimitsMeter />
          <RailLink
            label={t("rail.settings")}
            icon={Settings}
            active={route.name === "settings"}
            shortcut={commandKeys("settings")}
            onSelect={() => go({ name: "settings" })}
          />
        </div>
      </SlidingIndicatorScope>
    </nav>
  );
}
