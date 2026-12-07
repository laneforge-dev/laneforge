import { Bot, CircleDollarSign, Gauge, Inbox, LayoutGrid, Radar, Settings, Zap } from "lucide-react";
import { useLayoutEffect, useMemo, useState } from "react";
import { toast } from "sonner";
import type { AgentSession } from "../../api/types/agents";
import type { Repository } from "../../api/types/repositories";
import { findLaneContext } from "../../features/agent/timeline/laneFiles";
import { RemoveLaneDialog, type RemovableLane } from "../../features/radar/RemoveLaneDialog";
import { RemoveRepositoryDialog } from "../../features/settings/RemoveRepositoryDialog";
import { commandShortcutLabel } from "../../app/appCommands";
import { pendingBySession } from "../../features/agents/sessionState";
import { canToggleSessionArchive } from "../../features/agents/sessionArchive";
import type { Route } from "../../router/route";
import { folderName } from "../../lib/format";
import { navigate } from "../../router/useRoute";
import { useStore } from "../../state/createStore";
import { pendingInputsStore } from "../../state/pendingInputs";
import { useAttentionCount } from "../../features/pendingInputs/useAttentionCount";
import { agentsStore, hostStore, radarStore, repositoriesStore } from "../../state/stores";
import { archiveAgent, unarchiveAgent } from "../../state/actions";
import { groupAgents } from "../groupAgents";
import { handleSidebarKeyDown } from "../sidebarKeyboard";
import { useCollapsedGroups } from "../useCollapsedGroups";
import { RailGroup } from "./RailGroup";
import { RailLink } from "./RailLink";
import { RailRepoGroup } from "./RailRepoGroup";

interface AppRailProps {
  route: Route;
}

const railLimits = { groups: 8, sessionsPerGroup: 8 };

function activeGroupsFor(route: Route, repoGroups: ReturnType<typeof groupAgents>, activeSessionId: string | null): string[] {
  switch (route.name) {
    case "agents":
    case "needs-you":
    case "radar":
    case "diff":
    case "revision":
      return ["agents"];
    case "costs":
    case "optimization":
    case "limits":
      return ["usage"];
    case "agent": {
      const group = repoGroups.find((candidate) => candidate.sessions.some((session) => session.id === activeSessionId));
      return group ? ["repos", group.key] : ["repos"];
    }
    default:
      return [];
  }
}

export function AppRail({ route }: AppRailProps) {
  const agents = useStore(agentsStore);
  const repositories = useStore(repositoriesStore);
  const pendingInputs = useStore(pendingInputsStore);
  const host = useStore(hostStore);
  const attention = useAttentionCount();
  const { collapsed, toggle, expand } = useCollapsedGroups("laneforge.rail.collapsed");
  const activeSessionId = route.name === "agent" ? route.id : null;
  const pending = useMemo(() => pendingBySession(pendingInputs), [pendingInputs]);
  const repoGroups = useMemo(
    () =>
      groupAgents(
        Object.values(agents).filter((session) => !session.archivedAt || session.id === activeSessionId),
        repositories,
        railLimits,
        activeSessionId
      ),
    [agents, repositories, activeSessionId]
  );
  const radar = useStore(radarStore);
  const [removingLane, setRemovingLane] = useState<RemovableLane | null>(null);
  const [removingRepository, setRemovingRepository] = useState<Repository | null>(null);
  const toggleArchiveSession = async (session: AgentSession) => {
    if (!canToggleSessionArchive(session)) {
      return;
    }

    const title = session.title ?? "Untitled session";
    try {
      if (session.archivedAt) {
        await unarchiveAgent(session.id);
        toast.success(`Restored ${title}`);
      } else {
        await archiveAgent(session.id);
        toast.success(`Archived ${title}`);
      }
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "The session could not be updated.");
    }
  };
  const laneFor = (session: AgentSession): RemovableLane | null => {
    if (session.kind !== "Managed" || !session.repositoryId) {
      return null;
    }

    const lane = findLaneContext(radar[session.repositoryId], session.cwd)?.lane;
    if (lane) {
      return lane.isMainWorktree
        ? null
        : { repositoryId: session.repositoryId, id: lane.id, label: lane.name, branch: lane.branch ?? lane.name };
    }

    // Radar skips lanes it has nothing to report on; Laneforge-made lanes are always `lf/<name>`.
    if (!session.laneId) {
      return null;
    }

    const name = folderName(session.cwd);
    return { repositoryId: session.repositoryId, id: `branch:lf/${name}`, label: `lf/${name}`, branch: `lf/${name}` };
  };
  const isOpen = (key: string) => !collapsed.has(key);
  const routeKey = JSON.stringify(route);
  const activeGroupKeys = activeGroupsFor(route, repoGroups, activeSessionId).join("\n");

  useLayoutEffect(() => {
    if (activeGroupKeys) {
      expand(activeGroupKeys.split("\n"));
    }
  }, [routeKey, activeGroupKeys]);

  return (
    <nav
      aria-label="Main"
      onKeyDown={handleSidebarKeyDown}
      className="sticky top-0 flex h-full w-[var(--rail-width)] flex-none flex-col gap-1 overflow-hidden border-r border-line bg-[color-mix(in_srgb,var(--surface)_72%,var(--bg))] px-2.5 py-3.5 max-[720px]:w-[var(--rail-width-compact)] max-[720px]:items-center max-[720px]:px-1.5"
    >
      <div className="grid w-full min-w-0 max-w-full flex-none gap-0.5">
        <RailLink
          label="Cockpit"
          icon={LayoutGrid}
          active={route.name === "cockpit"}
          shortcut={commandShortcutLabel("cockpit")}
          onSelect={() => navigate({ name: "cockpit" })}
        />

        {host.kind === "connected" && !host.streamConnected && (
          <p role="status" className="px-2.5 text-[11px] text-warn max-[720px]:sr-only">Reconnecting…</p>
        )}

        <RailGroup label="Agents" expanded={isOpen("agents")} onToggle={() => toggle("agents")}>
          <RailLink
            label="Agents"
            icon={Bot}
            active={route.name === "agents"}
            containsActive={route.name === "agent"}
            shortcut={commandShortcutLabel("agents")}
            onSelect={() => navigate({ name: "agents" })}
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
            label="Radar"
            icon={Radar}
            active={route.name === "radar"}
            containsActive={route.name === "diff" || route.name === "revision"}
            shortcut={commandShortcutLabel("radar")}
            onSelect={() => navigate({ name: "radar", repositoryId: null })}
          />
        </RailGroup>
      </div>

      {repoGroups.length > 0 && (
        <div className="-mx-2.5 min-h-0 flex-initial overflow-x-hidden overflow-y-auto px-2.5 max-[720px]:hidden">
          <RailGroup label="Repositories" expanded={isOpen("repos")} onToggle={() => toggle("repos")} hideOnCompact>
            {repoGroups.map((group) => (
              <RailRepoGroup
                key={group.key}
                name={group.name}
                sessions={group.sessions}
                pending={pending}
                activeId={activeSessionId}
                expanded={isOpen(group.key)}
                onToggle={() => toggle(group.key)}
                repository={repositories.find((candidate) => `repo:${candidate.id}` === group.key)}
                laneFor={laneFor}
                onRemoveRepository={setRemovingRepository}
                onRemoveLane={setRemovingLane}
                onToggleArchiveSession={(session) => void toggleArchiveSession(session)}
              />
            ))}
          </RailGroup>
        </div>
      )}

      <div className="grid w-full min-w-0 max-w-full flex-none gap-0.5">
        <RailGroup label="Usage" expanded={isOpen("usage")} onToggle={() => toggle("usage")}>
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
          <RailLink
            label="Limits"
            icon={Gauge}
            active={route.name === "limits"}
            onSelect={() => navigate({ name: "limits" })}
          />
        </RailGroup>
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
      <RemoveLaneDialog lane={removingLane} onClose={() => setRemovingLane(null)} />
      <RemoveRepositoryDialog repository={removingRepository} onClose={() => setRemovingRepository(null)} />
    </nav>
  );
}
