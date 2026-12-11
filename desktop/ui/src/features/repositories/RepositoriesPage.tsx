import { FolderGit2, FolderSearch, Import, Plus } from "lucide-react";
import { useEffect, useLayoutEffect, useMemo, useState } from "react";
import { toast } from "sonner";
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from "@/components/ui/dropdown-menu";
import { Input } from "@/components/ui/input";
import type { Repository } from "../../api/types/repositories";
import { StatusDot } from "../../components/StatusDot";
import type { RailMenuItem } from "../../components/shell/RailItemMenu";
import { TreeGroup } from "../../components/shell/TreeGroup";
import { TreeRow } from "../../components/shell/TreeRow";
import { TwoPanePage } from "../../components/shell/TwoPanePage";
import { useCollapsedGroups } from "../../components/useCollapsedGroups";
import { laneRoute, type RepositoriesRoute } from "../../router/route";
import { navigate, replaceRoute } from "../../router/useRoute";
import { archiveAgent, cancelLaneDeletion, setEmptyLaneArchived, unarchiveAgent } from "../../state/actions";
import { useStore } from "../../state/createStore";
import { pendingInputsStore } from "../../state/pendingInputs";
import { agentsStore, radarStore, repositoriesStore } from "../../state/stores";
import { canToggleSessionArchive } from "../agents/sessionArchive";
import { RadarView } from "../radar/RadarView";
import { DeleteLaneDialog, type DeletableLane } from "../radar/DeleteLaneDialog";
import { addRepositoryFromPicker } from "../settings/addRepository";
import { scanFolderFromPicker } from "./scanFolder";
import { RemoveRepositoryDialog } from "../settings/RemoveRepositoryDialog";
import {
  activeLanes,
  allRepositoryLanes,
  findLane,
  isMainLane,
  laneStatusLabel,
  laneTone,
  matchesLane,
  relocatedLane,
  type LaneEntry
} from "./laneModel";
import { LaneView } from "./LaneView";
import { archivableLanes, deletableLanes, RepositoryLanesDialog, type RepositoryLanesAction } from "./RepositoryLanesDialogs";
import { openNewLane } from "./newLane";
import { openImportSessions } from "./importSessions";
import { SessionTarget } from "./SessionTarget";

interface RepositoriesPageProps {
  route: RepositoriesRoute;
}

const activeGroupKey = "active";

async function setLaneArchived(lane: LaneEntry, archived: boolean): Promise<void> {
  const targets = lane.runs.filter((run) => Boolean(run.archivedAt) !== archived);
  try {
    if (lane.runs.length === 0) {
      await setEmptyLaneArchived(lane.repositoryId, lane.id, archived);
    } else {
      await Promise.all(targets.map((run) => (archived ? archiveAgent(run.id) : unarchiveAgent(run.id))));
    }
    toast.success(archived ? `Archived ${lane.name}` : `Restored ${lane.name}`);
  } catch (error) {
    toast.error(error instanceof Error ? error.message : "The lane could not be updated.");
  }
}

async function cancelDeletion(lane: LaneEntry): Promise<void> {
  try {
    await cancelLaneDeletion(lane.repositoryId, lane.id);
    toast.success(`${lane.name} is no longer deleted`);
  } catch (error) {
    toast.error(error instanceof Error ? error.message : "The deletion could not be cancelled.");
  }
}

function canArchive(lane: LaneEntry): boolean {
  return !lane.archived && !lane.isMain && (lane.runs.length === 0 || lane.runs.every(canToggleSessionArchive));
}

export function RepositoriesPage({ route }: RepositoriesPageProps) {
  const repositories = useStore(repositoriesStore);
  const radar = useStore(radarStore);
  const agents = useStore(agentsStore);
  const inputs = useStore(pendingInputsStore);
  const { collapsed, toggle, expand } = useCollapsedGroups("laneforge.repositories.collapsed");
  const [query, setQuery] = useState("");
  const [showArchived, setShowArchived] = useState(false);
  const [deletingLane, setDeletingLane] = useState<DeletableLane | null>(null);
  const [lanesAction, setLanesAction] = useState<RepositoryLanesAction | null>(null);
  const [removingRepository, setRemovingRepository] = useState<Repository | null>(null);
  const pending = useMemo(() => new Set(inputs.map((input) => input.sessionId)), [inputs]);
  const groups = useMemo(
    () => allRepositoryLanes(repositories, radar, Object.values(agents), pending),
    [repositories, radar, agents, pending]
  );
  const active = useMemo(() => activeLanes(groups).filter((lane) => matchesLane(lane, query)), [groups, query]);
  const searching = query.trim().length > 0;
  const routeRepositoryId = route.name === "session" ? null : route.repositoryId;
  const routeLaneId = route.name === "lane" || route.name === "revision" ? route.laneId : null;
  const routeGroup = groups.find((group) => group.repository.id === routeRepositoryId);
  const routeSnapshot = routeRepositoryId ? radar[routeRepositoryId] : undefined;
  const currentLane = routeLaneId ? findLane(routeGroup, routeLaneId, routeSnapshot) : undefined;
  const relocated = routeLaneId && !currentLane ? relocatedLane(routeGroup, routeLaneId) : undefined;

  useEffect(() => {
    if (relocated && route.name === "lane") {
      replaceRoute({ ...route, laneId: relocated.id });
    }
  }, [relocated?.id]);

  useLayoutEffect(() => {
    if (routeRepositoryId && routeLaneId) {
      expand([routeRepositoryId]);
    }
  }, [routeRepositoryId, routeLaneId]);

  const isCurrent = (lane: LaneEntry) =>
    Boolean(routeLaneId) && lane.repositoryId === routeRepositoryId && lane.id === currentLane?.id;

  const laneMenu = (lane: LaneEntry): RailMenuItem[] => [
    ...(lane.status === "deleting" ? [{ label: "Cancel deletion", onSelect: () => void cancelDeletion(lane) }] : []),
    ...(lane.archived
      ? [{ label: "Unarchive lane", onSelect: () => void setLaneArchived(lane, false) }]
      : canArchive(lane)
        ? [{ label: "Archive lane", onSelect: () => void setLaneArchived(lane, true) }]
        : []),
    ...(lane.status !== "deleting" && (!lane.isMain || lane.runs.length > 0)
      ? [
          {
            label: lane.isMain ? "Delete chat…" : "Delete lane…",
            destructive: true,
            onSelect: () => setDeletingLane({ repositoryId: lane.repositoryId, id: lane.id, label: lane.name })
          }
        ]
      : [])
  ];

  const laneRow = (lane: LaneEntry, inActive: boolean) => {
    const changed = lane.radarLane?.changedFiles.length ?? 0;
    return (
      <TreeRow
        key={`${lane.repositoryId}/${lane.id}`}
        label={lane.name}
        leading={<StatusDot tone={laneTone(lane.status)} compact />}
        trailing={
          inActive ? (
            <>
              <span className="max-w-[45%] truncate text-[11px]">{lane.repositoryName}</span>
              <span className="sr-only">, {laneStatusLabel(lane.status)}</span>
            </>
          ) : (
            <span className="text-[11px] tabular-nums">
              {changed}
              <span className="sr-only">
                {" "}
                {changed === 1 ? "changed file" : "changed files"}, {laneStatusLabel(lane.status)}
                {lane.archived ? ", archived" : ""}
              </span>
            </span>
          )
        }
        active={isCurrent(lane)}
        muted={lane.archived}
        menuItems={laneMenu(lane)}
        onSelect={() => navigate(laneRoute(lane.repositoryId, lane.id))}
      />
    );
  };

  const repositoryTree = groups.flatMap((group) => {
    const nameMatches = searching && group.repository.name.toLowerCase().includes(query.trim().toLowerCase());
    const lanes = group.lanes
      .filter((lane) => showArchived || !lane.archived)
      .filter((lane) => nameMatches || matchesLane(lane, query));
    if (searching && lanes.length === 0 && !nameMatches) {
      return [];
    }

    return [
      <TreeGroup
        key={group.repository.id}
        label={group.repository.name}
        count={lanes.length}
        countDescription={lanes.length === 1 ? "lane" : "lanes"}
        expanded={searching || !collapsed.has(group.repository.id)}
        onToggle={() => toggle(group.repository.id)}
        active={route.name === "repositories" && route.repositoryId === group.repository.id}
        onSelect={() => navigate({ name: "repositories", repositoryId: group.repository.id })}
        menuItems={[
          { label: "New lane…", onSelect: () => openNewLane(group.repository.id) },
          { label: "Import sessions…", onSelect: () => openImportSessions(group.repository.id) },
          ...(archivableLanes(group).length > 0
            ? [{ label: "Archive all lanes…", onSelect: () => setLanesAction({ kind: "archive", group }) }]
            : []),
          ...(deletableLanes(group).length > 0
            ? [{ label: "Delete all lanes…", destructive: true, onSelect: () => setLanesAction({ kind: "delete", group }) }]
            : []),
          { label: "Remove repository…", destructive: true, onSelect: () => setRemovingRepository(group.repository) }
        ]}
      >
        {group.loading ? (
          <p className="px-2 py-1 text-[11px] text-faint">Loading lanes…</p>
        ) : lanes.length === 0 ? (
          <p className="px-2 py-1 text-[11px] text-faint">No lanes yet</p>
        ) : (
          lanes.map((lane) => laneRow(lane, false))
        )}
        <button
          type="button"
          onClick={() => openNewLane(group.repository.id)}
          className="flex min-h-7 w-full cursor-pointer items-center gap-2 rounded-[7px] px-2 text-left text-[12px] text-muted-foreground hover:bg-raised hover:text-text"
        >
          <Plus className="size-3.5" strokeWidth={1.8} aria-hidden="true" />
          New lane…
        </button>
      </TreeGroup>
    ];
  });

  const header = (
    <>
      <Input
        type="search"
        aria-label="Search repositories and lanes"
        placeholder="Search repositories and lanes"
        value={query}
        onChange={(event) => setQuery(event.target.value)}
        className="min-h-8 bg-surface py-1"
      />
      <label className="flex items-center gap-2 text-xs text-muted-foreground">
        <input
          type="checkbox"
          checked={showArchived}
          onChange={(event) => setShowArchived(event.target.checked)}
          className="accent-[var(--accent)]"
        />
        Show archived
      </label>
    </>
  );

  const tree = (
    <>
      {active.length > 0 && (
        <TreeGroup
          label="Active"
          count={active.length}
          countDescription={active.length === 1 ? "active lane" : "active lanes"}
          highlighted={active.some((lane) => lane.status === "waiting")}
          expanded={searching || !collapsed.has(activeGroupKey)}
          onToggle={() => toggle(activeGroupKey)}
        >
          {active.map((lane) => laneRow(lane, true))}
        </TreeGroup>
      )}
      <p className="px-[9px] pt-2 pb-1 text-[11px] font-bold tracking-[.12em] text-muted-foreground uppercase" aria-hidden="true">
        Repositories
      </p>
      {repositories.length === 0 ? (
        <p className="px-2 py-3 text-xs text-muted-foreground">No repositories yet.</p>
      ) : repositoryTree.length === 0 ? (
        <p className="px-2 py-3 text-xs text-muted-foreground">Nothing matches your search.</p>
      ) : (
        repositoryTree
      )}
    </>
  );

  const footerButton = "flex min-h-7 w-full cursor-pointer items-center gap-2 rounded-[7px] px-2 text-left text-xs text-muted-foreground hover:bg-raised hover:text-text";
  const footer = (
    <>
      <DropdownMenu>
        <DropdownMenuTrigger asChild>
          <button type="button" className={footerButton}>
            <Plus className="size-3.5" strokeWidth={1.8} aria-hidden="true" />
            Add repository…
          </button>
        </DropdownMenuTrigger>
        <DropdownMenuContent align="start" side="top">
          <DropdownMenuItem onSelect={() => void addRepositoryFromPicker()}>
            <FolderGit2 />
            Choose a repository…
          </DropdownMenuItem>
          <DropdownMenuItem onSelect={() => void scanFolderFromPicker()}>
            <FolderSearch />
            Scan a folder…
          </DropdownMenuItem>
        </DropdownMenuContent>
      </DropdownMenu>
      <button type="button" onClick={() => openImportSessions()} className={footerButton}>
        <Import className="size-3.5" strokeWidth={1.8} aria-hidden="true" />
        Import sessions…
      </button>
    </>
  );

  return (
    <TwoPanePage label="Repositories" scrollKey="repositories" header={header} tree={tree} footer={footer}>
      {route.name === "session" ? (
        <SessionTarget id={route.id} event={route.event ?? null} />
      ) : route.name === "repositories" ? (
        <RadarView repositoryId={route.repositoryId} />
      ) : (
        <LaneView
          key={`${route.repositoryId}/${currentLane?.id ?? route.laneId}`}
          route={route}
          repository={routeGroup?.repository}
          lane={currentLane}
          loading={!routeGroup || routeGroup.loading || (isMainLane(route.laneId, routeSnapshot) && !currentLane)}
        />
      )}
      <DeleteLaneDialog lane={deletingLane} onClose={() => setDeletingLane(null)} />
      <RepositoryLanesDialog action={lanesAction} onClose={() => setLanesAction(null)} />
      <RemoveRepositoryDialog repository={removingRepository} onClose={() => setRemovingRepository(null)} />
    </TwoPanePage>
  );
}
