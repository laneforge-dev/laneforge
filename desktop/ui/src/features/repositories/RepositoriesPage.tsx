import { FileDiff, ListFilter, Plus } from "lucide-react";
import { Eyebrow } from "../../components/Eyebrow";
import { RadarView } from "./lanes/RadarView";
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip";
import { useLayoutEffect, useMemo, useRef, useState, type ReactNode } from "react";
import { DropdownMenu, DropdownMenuCheckboxItem, DropdownMenuContent, DropdownMenuLabel, DropdownMenuTrigger } from "@/components/ui/dropdown-menu";
import { FilterMenuFooter } from "@/components/filters/FilterMenuFooter";
import { Button } from "@/components/ui/button";
import { SearchField } from "@/components/SearchField";
import { Hint } from "@/components/Hint";
import { useFlipList } from "@/lib/motion";
import { t } from "@/i18n";
import { LaneStatusHint } from "../../components/lanes/LaneStatusHint";
import { LaneStatusMark } from "../../components/lanes/LaneStatusMark";
import { laneConflictLabel } from "../../domain/radar/baseConflicts";
import type { RailMenuItem } from "../../components/shell/RailItemMenu";
import { TreeGroup } from "../../components/shell/TreeGroup";
import { TreeRow } from "../../components/shell/TreeRow";
import { TwoPanePage } from "../../components/shell/TwoPanePage";
import { AddRepositoryMenu, RepositoriesStrip } from "./RepositoriesStrip";
import { RepositorySearchFlyout } from "./RepositorySearchFlyout";
import { useCollapsedGroups } from "../../components/lanes/useCollapsedGroups";
import { laneRoute, type RepositoriesRoute } from "../../router/route";
import { navigate } from "../../router/useRoute";
import { useStore } from "../../state/createStore";
import { arrivingLanesStore } from "../../domain/lanes/arrivingLanes";
import { heldReadSessionsStore } from "../../domain/lanes/heldReadSessions";
import { repositoryLaneKey } from "../../domain/lanes/laneKeySet";
import { hiddenLanesStore } from "../../domain/lanes/hiddenLanes";
import { pendingInputsStore } from "../../domain/pendingInputs/pendingInputs";
import { agentsStore, radarStore, repositoriesStore } from "../../state/stores";
import { DeleteLaneDialog, type DeletableLane } from "./lanes/DeleteLaneDialog";
import {
  activeLanes,
  allRepositoryLanes,
  findLane,
  isMainLane,
  laneStatusLabel,
  matchesLane,
  type LaneEntry
} from "../../domain/lanes/laneModel";
import { LaneView } from "./LaneView";
import { useRepositoryActions } from "./repositoryActions";
import { useRevealCurrentLane } from "./useRevealCurrentLane";
import { laneManageItems } from "../../domain/radar/laneMenu";
import { LinkTaskDialog, type LinkableLane } from "./lanes/LinkTaskDialog";
import { openNewLane } from "../../domain/lanes/newLane";
import { SessionTarget } from "./SessionTarget";
import { RepositoryPage } from "./RepositoryPage";

interface RepositoriesPageProps {
  route: RepositoriesRoute;
}

const activeGroupKey = "active";

function activeHint(lanes: LaneEntry[]): string {
  const waiting = lanes.filter((lane) => lane.status === "waiting").length;
  return t("repositories.tree.activeHintCount", { count: lanes.length, waiting });
}

function ChangedCount({ count, children }: { count: number; children: ReactNode }) {
  if (count === 0) {
    return (
      <span className="text-[11px] tabular-nums">
        <span className="sr-only">{count}</span>
        {children}
      </span>
    );
  }

  return (
    <Hint label={t("repositories.tree.changedHint", { count })} side="right">
      <span data-changed-count="" className="inline-flex items-center gap-1 text-[11px] tabular-nums">
        <FileDiff className="size-3" strokeWidth={1.8} aria-hidden="true" />
        {count}
        {children}
      </span>
    </Hint>
  );
}

export function RepositoriesPage({ route }: RepositoriesPageProps) {
  const repositories = useStore(repositoriesStore);
  const radar = useStore(radarStore);
  const agents = useStore(agentsStore);
  const inputs = useStore(pendingInputsStore);
  const hidden = useStore(hiddenLanesStore);
  const arriving = useStore(arrivingLanesStore);
  const held = useStore(heldReadSessionsStore);
  const { collapsed, toggle, expand } = useCollapsedGroups("laneforge.repositories.collapsed");
  const [query, setQuery] = useState("");
  const [showArchived, setShowArchived] = useState(false);
  const [deletingLane, setDeletingLane] = useState<DeletableLane | null>(null);
  const [linkingLane, setLinkingLane] = useState<LinkableLane | null>(null);
  const repositoryActions = useRepositoryActions();
  const pending = useMemo(() => new Set(inputs.map((input) => input.sessionId)), [inputs]);
  const groups = useMemo(
    () => allRepositoryLanes(repositories, radar, Object.values(agents), pending, hidden),
    [repositories, radar, agents, pending, hidden]
  );
  const active = useMemo(() => activeLanes(groups, held).filter((lane) => matchesLane(lane, query)), [groups, held, query]);
  const searching = query.trim().length > 0;
  const treeContent = useRef<HTMLDivElement>(null);
  useFlipList(treeContent, `${query.trim()}\u0000${showArchived}`);
  const routeRepositoryId = route.name === "session" ? null : route.repositoryId;
  const routeLaneId = route.name === "lane" || route.name === "revision" ? route.laneId : null;
  const routeGroup = groups.find((group) => group.repository.id === routeRepositoryId);
  const currentLane = routeLaneId ? findLane(routeGroup, routeLaneId) : undefined;

  useLayoutEffect(() => {
    if (routeRepositoryId && routeLaneId) {
      expand([routeRepositoryId]);
    }
  }, [routeRepositoryId, routeLaneId]);

  useRevealCurrentLane(
    treeContent,
    currentLane && !collapsed.has(currentLane.repositoryId) ? `${currentLane.repositoryId}/${currentLane.id}` : null
  );

  const isCurrent = (lane: LaneEntry) =>
    Boolean(routeLaneId) && lane.repositoryId === routeRepositoryId && lane.id === currentLane?.id;

  const laneMenu = (lane: LaneEntry): RailMenuItem[] =>
    laneManageItems(lane, {
      link: () => setLinkingLane({ repositoryId: lane.repositoryId, id: lane.id, label: lane.name }),
      remove: () => setDeletingLane({ repositoryId: lane.repositoryId, id: lane.id, label: lane.name })
    })
      .filter((item) => !item.disabled)
      .map((item) => ({ label: item.label, destructive: item.destructive, onSelect: item.run }));

  const laneRow = (lane: LaneEntry, inActive: boolean) => {
    const changed = lane.radarLane?.changedFiles.length ?? 0;
    const conflict = lane.status === "deleting" ? null : laneConflictLabel(lane.radarLane);
    return (
      <TreeRow
        key={`${lane.repositoryId}/${lane.id}`}
        flipKey={`${inActive ? "active" : "repository"}/${lane.repositoryId}/${lane.id}`}
        label={lane.name}
        detail={lane.isMain ? null : lane.branch}
        hint={inActive ? t("repositories.tree.activeHint", { lane: lane.name, repository: lane.repositoryName }) : undefined}
        leading={
          <LaneStatusHint lane={lane} label={conflict} side="right">
            <LaneStatusMark lane={lane} />
          </LaneStatusHint>
        }
        trailing={
          inActive ? (
            <>
              <span className="max-w-[30%] truncate text-[11px]">{lane.repositoryName}</span>
              <span className="sr-only">{t("repositories.tree.laneStatus", { status: conflict ?? laneStatusLabel(lane.status) })}</span>
            </>
          ) : (
            <ChangedCount count={changed}>
              <span className="sr-only">
                {t("repositories.tree.laneFacts", { count: changed, status: conflict ?? laneStatusLabel(lane.status), archived: lane.archived ? "yes" : "no" })}
              </span>
            </ChangedCount>
          )
        }
        active={isCurrent(lane)}
        muted={lane.archived}
        menuItems={laneMenu(lane)}
        onSelect={() => navigate(laneRoute(lane.repositoryId, lane.id))}
      />
    );
  };

  const visibleLanes = (group: (typeof groups)[number]) => {
    const nameMatches = searching && group.repository.name.toLowerCase().includes(query.trim().toLowerCase());
    const lanes = group.lanes
      .filter((lane) => showArchived || !lane.archived)
      .filter((lane) => nameMatches || matchesLane(lane, query));
    return searching && lanes.length === 0 && !nameMatches ? null : lanes;
  };

  const repositoryTree = groups.flatMap((group) => {
    const lanes = visibleLanes(group);
    if (!lanes) {
      return [];
    }

    return [
      <TreeGroup
        key={group.repository.id}
        label={group.repository.name}
        revealId={group.repository.id}
        flipKey={`group/${group.repository.id}`}
        count={lanes.length}
        countDescription={t("repositories.tree.lanes", { count: lanes.length })}
        countHint={t(searching ? "repositories.tree.lanesMatchingHint" : "repositories.tree.lanesHint", { count: lanes.length })}
        expanded={searching || !collapsed.has(group.repository.id)}
        onToggle={() => toggle(group.repository.id)}
        active={route.name === "repositories" && route.repositoryId === group.repository.id}
        onSelect={() => navigate({ name: "repositories", repositoryId: group.repository.id })}
        menuItems={repositoryActions.items(group)}
        countWhileCollapsed
        addLabel={t("repositories.tree.newLaneIn", { name: group.repository.name })}
        onAdd={() => openNewLane(group.repository.id)}
      >
        {group.loading ? (
          <p className="px-2 py-1 text-[11px] text-muted-foreground">{t("repositories.tree.loadingLanes")}</p>
        ) : (
          lanes.map((lane) => laneRow(lane, false))
        )}
      </TreeGroup>
    ];
  });

  const filterLabel = t(showArchived ? "repositories.tree.filterActive" : "repositories.tree.filter");

  const filterItems = (
    <>
      <DropdownMenuLabel>{t("repositories.tree.filter")}</DropdownMenuLabel>
      <DropdownMenuCheckboxItem checked={showArchived} onCheckedChange={(checked) => setShowArchived(checked === true)}>
        {t("repositories.tree.showArchived")}
      </DropdownMenuCheckboxItem>
      <FilterMenuFooter active={showArchived} onClear={() => setShowArchived(false)} className="min-h-7 py-1 text-[12px]" />
    </>
  );

  const header = (
    <div className="flex items-center gap-1.5">
      <SearchField
        value={query}
        onChange={setQuery}
        label={t("repositories.tree.search")}
        placeholder={t("repositories.tree.searchPlaceholder")}
        className="w-auto min-w-0 flex-1 px-2.5"
        primary
      />
      <DropdownMenu>
        <Tooltip>
          <TooltipTrigger asChild>
            <DropdownMenuTrigger asChild>
              <Button
                variant={showArchived ? "selected" : "ghost"}
                size="icon-sm"
                aria-label={filterLabel}
              >
                <ListFilter aria-hidden="true" />
              </Button>
            </DropdownMenuTrigger>
          </TooltipTrigger>
          <TooltipContent>{filterLabel}</TooltipContent>
        </Tooltip>
        <DropdownMenuContent align="end" className="w-48">
          {filterItems}
        </DropdownMenuContent>
      </DropdownMenu>
    </div>
  );

  const tree = (
    <div ref={treeContent} className="grid min-w-0 content-start gap-0.5">
      {active.length > 0 && (
        <TreeGroup
          label={t("repositories.tree.active")}
          flipKey="group/active"
          count={active.length}
          countDescription={t("repositories.tree.activeLanes", { count: active.length })}
          countHint={activeHint(active)}
          highlighted={active.some((lane) => lane.status === "waiting")}
          expanded={searching || !collapsed.has(activeGroupKey)}
          onToggle={() => toggle(activeGroupKey)}
        >
          {active.map((lane) => laneRow(lane, true))}
        </TreeGroup>
      )}
      {repositories.length > 0 && (
        <p data-flip-key="repositories-heading" className="px-2 pt-2 pb-1" aria-hidden="true">
          <Eyebrow>{t("radar.header.title")}</Eyebrow>
        </p>
      )}
      {repositories.length > 0 &&
        (repositoryTree.length === 0 ? (
          <p data-flip-key="no-match" className="px-2 py-3 text-xs text-muted-foreground">
            {t("repositories.tree.noMatch")}
          </p>
        ) : (
          repositoryTree
        ))}
    </div>
  );

  return (
    <TwoPanePage
      label={t("radar.header.title")}
      scrollKey="repositories"
      header={header}
      strip={
        <RepositoriesStrip
          groups={groups}
          activeRepositoryId={routeRepositoryId}
          filterLabel={filterLabel}
          filtered={showArchived}
          filterItems={filterItems}
          search={<RepositorySearchFlyout groups={groups} query={query} onQuery={setQuery} showArchived={showArchived} />}
        />
      }
      tree={tree}
      footer={
        <AddRepositoryMenu side="top">
          <Button type="button" variant="ghost" className="min-h-8 w-full justify-start gap-2 rounded-md px-2 text-[13px] font-normal text-muted-foreground hover:bg-raised hover:text-text">
            <Plus className="size-4" strokeWidth={1.8} aria-hidden="true" />
            {t("repositories.tree.addRepository")}
          </Button>
        </AddRepositoryMenu>
      }
    >
      {route.name === "session" ? (
        <SessionTarget id={route.id} event={route.event ?? null} />
      ) : route.name === "repositories" ? (
        route.repositoryId ? (
          <RepositoryPage key={route.repositoryId} repositoryId={route.repositoryId} tab={route.tab ?? "lanes"} overlapPage={route.overlap ?? "overview"} />
        ) : (
          <RadarView repositoryId={null} />
        )
      ) : (
        <LaneView
          key={`${route.repositoryId}/${currentLane?.id ?? route.laneId}`}
          route={route}
          repository={routeGroup?.repository}
          lane={currentLane}
          loading={!routeGroup || routeGroup.loading || arriving.has(repositoryLaneKey(route.repositoryId, route.laneId)) || (isMainLane(route.laneId, routeGroup.repository) && !currentLane)}
        />
      )}
      <DeleteLaneDialog lane={deletingLane} onClose={() => setDeletingLane(null)} />
      <LinkTaskDialog lane={linkingLane} onClose={() => setLinkingLane(null)} />
      {repositoryActions.dialogs}
    </TwoPanePage>
  );
}
