import { useMemo, useRef, useState, type KeyboardEvent, type MouseEvent, type ReactNode } from "react";
import {
  CircleX,
  Ellipsis,
  FileDiff,
  GitMerge,
  GitPullRequest,
  Play,
  RefreshCw,
  Reply,
  Square,
  type LucideIcon
} from "lucide-react";
import { DisplayText, t, type MessageKey } from "@/i18n";
import { cn } from "@/lib/utils";
import { ariaKeyShortcuts } from "@/lib/keys";
import { StatusIcon, type StatusTone } from "@/components/StatusIcon";
import { StatusDot } from "@/components/StatusDot";
import type { SessionTone } from "../../../domain/lanes/sessionState";
import { Button } from "@/components/ui/button";
import { DropdownMenu, DropdownMenuContent, DropdownMenuTrigger } from "@/components/ui/dropdown-menu";
import type { DisplayText as DisplayTextValue } from "../../../api/types/common";
import type { PendingInput } from "../../../api/types/pendingInputs";
import { DeleteLaneDialog, type DeletableLane } from "./DeleteLaneDialog";
import { Hint } from "../../../components/Hint";
import { Chip } from "../../../components/Chip";
import type { LaneGitCommand, LaneGitRequest } from "../../../domain/laneGit/laneGitRequest";
import type { LaneEntry } from "../../../domain/lanes/laneModel";
import { useRepositoryLanes } from "../../../domain/lanes/useRepositoryLanes";
import { buildLaneRows, type LaneRow, type LaneRowAction, type LaneRowStatus } from "../../../domain/radar/laneRows";
import { useAgentLabel } from "../../../domain/agentCatalog/agentCatalogStore";
import { buildOverlapReport } from "../../../domain/radar/overlapReport";
import type { RadarRepoModel } from "../../../domain/radar/workspaceRadar";
import { useTasks } from "../../../domain/tasks/taskStore";
import { lastActivityHint, shortAge } from "../../../lib/format";
import { behindWarningThreshold } from "../../../domain/radar/laneRows";
import { useRetainedValue } from "../../../lib/useRetainedValue";
import { openOverlapPage } from "../overlap/overlapNavigation";
import { LaneOverlapCell } from "./LaneOverlapCell";
import { useLaneGitHost } from "./laneGitHost";
import {
  canAskAgent,
  checkOverlapsWithAgent,
  copyLanePath,
  openLaneChat,
  openLaneDiff,
  openLaneInEditor,
  resolveWithAgent,
  stopLaneAgent,
  updateWithAgent
} from "../../../domain/radar/laneRowActions";
import { laneMenuGroups, type LaneMenuGroupModel } from "../../../domain/radar/laneMenu";
import { LaneMenuGroups } from "./LaneMenuGroups";
import { laneShortcutKeys, laneShortcutOf, type LaneShortcut } from "../../../domain/radar/laneShortcuts";
import { LaneName } from "../../../components/lanes/LaneName";
import { laneRoute } from "../../../router/route";
import { sharedElementProps } from "../../../router/routeTransition";
import { LinkTaskDialog, type LinkableLane } from "./LinkTaskDialog";

interface RadarLaneListProps {
  repo: RadarRepoModel;
  errors: Map<string, DisplayTextValue>;
  pending: Map<string, PendingInput>;
  now: number;
}

type StatusLook = { kind: "icon"; icon: LucideIcon; tone: StatusTone } | { kind: "dot"; tone: SessionTone };

const statusLooks: Record<LaneRowStatus, StatusLook> = {
  error: { kind: "icon", icon: CircleX, tone: "error" },
  needsYou: { kind: "dot", tone: "waiting" },
  working: { kind: "dot", tone: "live" },
  conflict: { kind: "icon", icon: GitMerge, tone: "error" },
  failed: { kind: "dot", tone: "failed" },
  unread: { kind: "dot", tone: "observed" },
  done: { kind: "dot", tone: "idle" },
  merged: { kind: "dot", tone: "idle" },
  noAgent: { kind: "dot", tone: "idle" },
  main: { kind: "dot", tone: "idle" }
};

const actionLooks: Record<LaneRowAction, { icon: LucideIcon; label: MessageKey; shortcut?: LaneShortcut }> = {
  respond: { icon: Reply, label: "radar.lanes.action.respond", shortcut: "open" },
  stop: { icon: Square, label: "radar.lanes.action.stop" },
  resolve: { icon: GitMerge, label: "radar.lanes.action.resolve", shortcut: "resolve" },
  start: { icon: Play, label: "radar.lanes.action.start", shortcut: "open" },
  updateWithAgent: { icon: RefreshCw, label: "radar.lanes.action.update" },
  ship: { icon: GitPullRequest, label: "radar.lanes.action.ship" }
};

const gridColumns =
  "grid grid-cols-[16px_minmax(0,1fr)_minmax(0,170px)_112px_84px_52px_92px] items-center gap-x-3 @max-3xl/radar:grid-cols-[16px_minmax(0,1fr)_112px_84px_92px] @max-xl/radar:grid-cols-[16px_minmax(0,1fr)_92px]";

const wideOnly = "@max-3xl/radar:hidden";
const mediumUp = "@max-xl/radar:hidden";

interface MenuState {
  rowId: string;
  left: number;
  top: number;
  align: "start" | "end";
  pointer: boolean;
}

const statusExplanations: Record<LaneRowStatus, MessageKey> = {
  error: "radar.lanes.explain.error",
  needsYou: "radar.lanes.explain.needsYou",
  working: "radar.lanes.explain.working",
  conflict: "radar.lanes.explain.conflict",
  failed: "radar.lanes.explain.failed",
  unread: "radar.lanes.explain.unread",
  done: "radar.lanes.explain.done",
  merged: "radar.lanes.explain.merged",
  noAgent: "radar.lanes.explain.noAgent",
  main: "radar.lanes.explain.main"
};

function RowStatusIcon({ row }: { row: LaneRow }) {
  const look = statusLooks[row.status];
  const label = row.error ? t("radar.lanes.state.error") : row.stateText;
  const icon =
    look.kind === "icon" ? (
      <StatusIcon tone={look.tone} icon={look.icon} role="img" aria-label={label} data-status={row.status} className="size-3" />
    ) : (
      <span role="img" aria-label={label} data-status={row.status} className="grid size-3.5 place-items-center">
        <StatusDot tone={look.tone} compact />
      </span>
    );

  return (
    <Hint
      side="right"
      label={
        <span className="grid max-w-[240px] gap-0.5">
          <span className="font-medium first-letter:uppercase">{label}</span>
          <span className="tooltip-secondary">{t(statusExplanations[row.status])}</span>
        </span>
      }
    >
      <span className="inline-flex">{icon}</span>
    </Hint>
  );
}

function LaneBlock({ row, repositoryId }: { row: LaneRow; repositoryId: string }) {
  return (
    <span className="grid min-w-0 gap-0.5">
      <LaneName as="strong" name={row.label} branch={row.model.isMain ? null : row.model.lane.branch} className="text-[13px] font-medium" {...sharedElementProps(laneRoute(repositoryId, row.id))} />
      <span className="flex min-w-0 items-center gap-1.5 text-xs text-muted-foreground">
        {row.taskKeys.map((key) => (
          <Chip key={key} data-task-chip="" className="h-4 flex-none px-1 font-mono text-[11px] leading-4 group-hover/row:bg-surface">
            {key}
          </Chip>
        ))}
        {row.error ? (
          <span className="min-w-0 truncate">
            <DisplayText value={row.error} />
          </span>
        ) : (
          <span className="min-w-0 truncate">
            {row.agentLabel ? t("radar.lanes.detail", { agent: row.agentLabel, state: row.stateText }) : row.stateText}
          </span>
        )}
      </span>
    </span>
  );
}

function ChangesCell({ row }: { row: LaneRow }) {
  const changes = row.changes;
  if (changes.kind === "none") {
    return <span className="text-muted-foreground">{t("radar.lanes.none")}</span>;
  }

  if (changes.kind === "files") {
    return (
      <Hint label={t("repositories.tree.changedHint", { count: changes.files })}>
        <span data-lane-changes="" className="text-muted-foreground tabular-nums">{t("radar.lanes.changes.files", { count: changes.files })}</span>
      </Hint>
    );
  }

  const label = t("radar.lanes.changes.label", { additions: changes.additions, deletions: changes.deletions, files: changes.files });
  return (
    <Hint label={label}>
      <span data-lane-changes="" className="flex w-fit items-baseline gap-1 font-mono text-xs tabular-nums" aria-label={label}>
        <span className="text-good">{t("radar.lanes.changes.additions", { count: changes.additions })}</span>
        {changes.deletions > 0 && <span className="text-destructive">{t("radar.lanes.changes.deletions", { count: changes.deletions })}</span>}
        <span className="text-muted-foreground">{t("radar.lanes.changes.count", { count: changes.files })}</span>
      </span>
    </Hint>
  );
}

function BaseCell({ row, baseBranch }: { row: LaneRow; baseBranch: string }) {
  if (row.merging) {
    return <span className="font-mono text-xs text-muted-foreground">{t("radar.lanes.base.merging")}</span>;
  }

  const label = t("radar.lanes.base.label", { ahead: row.aheadBy, behind: row.behindBy, base: baseBranch });
  const hint = row.behindWarning ? t("radar.lanes.base.behindWarning", { label, threshold: behindWarningThreshold }) : label;
  return (
    <Hint label={hint}>
      <span data-lane-base="" className="flex w-fit items-baseline gap-1.5 font-mono text-xs tabular-nums" aria-label={label}>
        <span className="text-muted-foreground">{t("radar.lanes.base.ahead", { count: row.aheadBy })}</span>
        <span data-behind-warning={row.behindWarning || undefined} className={row.behindWarning ? "font-medium text-text" : "text-muted-foreground"}>
          {t("radar.lanes.base.behind", { count: row.behindBy })}
        </span>
      </span>
    </Hint>
  );
}

function ActionButton({
  label,
  shortcut,
  icon: Icon,
  onClick,
  focusable,
  ...props
}: {
  label: string;
  shortcut?: LaneShortcut;
  icon: LucideIcon;
  onClick: (event: MouseEvent<HTMLButtonElement>) => void;
  focusable: boolean;
  "aria-haspopup"?: "menu";
  "aria-expanded"?: boolean;
}) {
  const keys = shortcut ? laneShortcutKeys(shortcut) : undefined;
  return (
    <Hint label={label} keys={keys}>
      <Button
        variant="ghost"
        size="icon-sm"
        tabIndex={focusable ? 0 : -1}
        aria-label={label}
        aria-keyshortcuts={keys ? ariaKeyShortcuts(keys) : undefined}
        className="size-7 text-muted-foreground hover:text-text"
        onClick={(event) => {
          event.stopPropagation();
          onClick(event);
        }}
        {...props}
      >
        <Icon aria-hidden="true" className="size-3.5" />
      </Button>
    </Hint>
  );
}

export function RadarLaneList({ repo, errors, pending, now }: RadarLaneListProps) {
  const repositoryId = repo.repository.id;
  const baseBranch = repo.snapshot?.baseBranch ?? repo.repository.baseBranch;
  const { byId } = useTasks();
  const { groups } = useRepositoryLanes();
  const GitHost = useLaneGitHost();
  const agentLabel = useAgentLabel();
  const rows = useMemo(() => buildLaneRows(repo, pending, errors, Object.values(byId), agentLabel), [repo, pending, errors, byId, agentLabel]);
  const entries = useMemo(() => {
    const group = groups.find((candidate) => candidate.repository.id === repositoryId);
    const byLane = new Map<string, LaneEntry>();
    group?.lanes.forEach((lane) => byLane.set(lane.id, lane));
    if (group?.mainLane) {
      byLane.set(group.mainLane.id, group.mainLane);
    }
    return byLane;
  }, [groups, repositoryId]);
  const overlapPage = useMemo(() => {
    const report = buildOverlapReport(repo);
    return report.conflicts.length > 0 ? "conflicts" : report.shared.length > 0 ? "shared" : "overview";
  }, [repo]);
  const [focusedId, setFocusedId] = useState<string | null>(null);
  const [menu, setMenu] = useState<MenuState | null>(null);
  const [removing, setRemoving] = useState<DeletableLane | null>(null);
  const [linking, setLinking] = useState<LinkableLane | null>(null);
  const [gitRequest, setGitRequest] = useState<LaneGitRequest | null>(null);
  const rowRefs = useRef(new Map<string, HTMLDivElement>());
  const afterMenu = useRef<(() => void) | null>(null);
  const requestCount = useRef(0);
  const activeId = rows.some((row) => row.id === focusedId) ? focusedId : (rows[0]?.id ?? null);
  const shownMenu = useRetainedValue(menu);
  const menuRow = rows.find((row) => row.id === shownMenu?.rowId) ?? null;
  const gitEntry = gitRequest ? entries.get(gitRequest.laneId) : undefined;

  const requestGit = (row: LaneRow, command: LaneGitCommand) => {
    requestCount.current += 1;
    setGitRequest({ id: requestCount.current, laneId: row.id, command });
  };

  const remove = (row: LaneRow) => setRemoving({ repositoryId, id: row.id, label: row.label });
  const canGit = (row: LaneRow) => GitHost !== null && !row.model.isMain && entries.has(row.id);
  const agentEntry = (row: LaneRow) => {
    const entry = entries.get(row.id);
    return !row.model.isMain && canAskAgent(entry) ? entry : null;
  };

  const runPrimary = (row: LaneRow, action: LaneRowAction) => {
    const entry = agentEntry(row);
    switch (action) {
      case "respond":
      case "start":
        openLaneChat(repositoryId, row);
        return;
      case "stop":
        void stopLaneAgent(row);
        return;
      case "resolve":
        if (entry) {
          resolveWithAgent(repositoryId, row, entry);
        }
        return;
      case "updateWithAgent":
        if (entry) {
          void updateWithAgent(row, entry);
        }
        return;
      case "ship":
        requestGit(row, "ship");
        return;
    }
  };

  const primaryAvailable = (row: LaneRow): LaneRowAction | null => {
    const action = row.primary;
    if (!action) {
      return null;
    }

    if ((action === "resolve" || action === "updateWithAgent") && !agentEntry(row)) {
      return null;
    }

    if (action === "ship" && !canGit(row)) {
      return null;
    }

    return action;
  };

  const menuGroups = (row: LaneRow): LaneMenuGroupModel[] =>
    laneMenuGroups(row, {
      repositoryId,
      repositoryPath: repo.repository.path,
      baseBranch,
      entry: entries.get(row.id),
      canGit: canGit(row),
      requestGit: (command) => requestGit(row, command),
      link: () => setLinking({ repositoryId, id: row.id, label: row.label }),
      remove: () => remove(row)
    });

  const openMenuAt = (row: LaneRow, left: number, top: number, align: MenuState["align"], pointer: boolean) => {
    setFocusedId(row.id);
    setMenu({ rowId: row.id, left, top, align, pointer });
  };

  const focusRow = (id: string | undefined) => {
    if (!id) {
      return;
    }
    setFocusedId(id);
    rowRefs.current.get(id)?.focus();
  };

  const onRowKeyDown = (event: KeyboardEvent<HTMLDivElement>, row: LaneRow, index: number) => {
    if (event.target !== event.currentTarget) {
      return;
    }

    if (event.key === "ArrowDown" || event.key === "ArrowUp") {
      event.preventDefault();
      focusRow(rows[index + (event.key === "ArrowDown" ? 1 : -1)]?.id);
      return;
    }

    if (event.key === "Home" || event.key === "End") {
      event.preventDefault();
      focusRow((event.key === "Home" ? rows[0] : rows.at(-1))?.id);
      return;
    }

    if (event.key === "ContextMenu" || (event.key === "F10" && event.shiftKey)) {
      event.preventDefault();
      const rect = event.currentTarget.getBoundingClientRect();
      openMenuAt(row, rect.left + 24, rect.bottom, "start", false);
      return;
    }

    const shortcut = laneShortcutOf(event);
    if (!shortcut) {
      return;
    }

    const entry = agentEntry(row);
    switch (shortcut) {
      case "open":
        event.preventDefault();
        openLaneChat(repositoryId, row);
        return;
      case "diff":
        event.preventDefault();
        openLaneDiff(repositoryId, row);
        return;
      case "editor":
        event.preventDefault();
        void openLaneInEditor(repositoryId, row);
        return;
      case "copyPath":
        event.preventDefault();
        void copyLanePath(row.model.lane.worktreePath ?? (row.model.isMain ? repo.repository.path : null));
        return;
      case "delete":
        if (!row.model.isMain) {
          event.preventDefault();
          remove(row);
        }
        return;
      case "resolve":
        event.preventDefault();
        if ((row.merging || row.baseConflict) && row.status !== "working" && entry) {
          resolveWithAgent(repositoryId, row, entry);
        }
        return;
    }
  };

  const renderRow = (row: LaneRow, index: number): ReactNode => {
    const primary = primaryAvailable(row);
    const look = primary ? actionLooks[primary] : null;
    const menuOpen = menu?.rowId === row.id;
    const entry = agentEntry(row);
    const focusable = row.id === activeId;
    return (
      <div
        key={row.id}
        ref={(element) => {
          if (element) {
            rowRefs.current.set(row.id, element);
          } else {
            rowRefs.current.delete(row.id);
          }
        }}
        role="row"
        tabIndex={row.id === activeId ? 0 : -1}
        aria-label={t("radar.lanes.row", { lane: row.label, state: row.error ? t("radar.lanes.state.error") : row.stateText })}
        data-lane-row={row.id}
        data-flip-key={row.id}
        data-status={row.status}
        className={cn(
          gridColumns,
          "group/row relative h-[52px] cursor-pointer rounded-md px-3 py-2 outline-none transition-colors duration-fast hover:bg-raised focus-visible:bg-raised focus-ring-inset",
          menuOpen && "bg-raised"
        )}
        onFocus={(event) => {
          if (event.target === event.currentTarget) {
            setFocusedId(row.id);
          }
        }}
        onClick={() => openLaneChat(repositoryId, row)}
        onBlur={(event) => delete event.currentTarget.dataset.quietFocus}
        onKeyDown={(event) => {
          delete event.currentTarget.dataset.quietFocus;
          onRowKeyDown(event, row, index);
        }}
        onContextMenu={(event) => {
          event.preventDefault();
          openMenuAt(row, event.clientX, event.clientY, "start", true);
        }}
      >
        <span role="cell" className="flex items-center">
          <RowStatusIcon row={row} />
        </span>
        <span role="cell" className="min-w-0">
          <LaneBlock row={row} repositoryId={repositoryId} />
        </span>
        <span role="cell" className={cn("min-w-0", wideOnly)}>
          <LaneOverlapCell
            laneLabel={row.label}
            partners={row.partners}
            canAsk={entry !== null && row.status !== "working"}
            onView={() => openOverlapPage(repositoryId, overlapPage)}
            onAsk={() => entry && void checkOverlapsWithAgent(row, entry)}
          />
        </span>
        <span role="cell" className={cn("min-w-0", mediumUp)}>
          <ChangesCell row={row} />
        </span>
        <span role="cell" className={cn("min-w-0", mediumUp)}>
          <BaseCell row={row} baseBranch={baseBranch} />
        </span>
        <span role="cell" className={cn("min-w-0 text-xs text-muted-foreground tabular-nums", wideOnly)}>
          <Hint label={lastActivityHint(row.activeAt, now)}>
            <span data-lane-age="">{shortAge(row.activeAt, now)}</span>
          </Hint>
        </span>
        <span
          role="cell"
          data-lane-actions=""
          className={cn(
            "flex items-center justify-end gap-0.5"
          )}
        >
          {look && primary ? (
            <ActionButton focusable={focusable} label={t(look.label)} shortcut={look.shortcut} icon={look.icon} onClick={() => runPrimary(row, primary)} />
          ) : (
            <span aria-hidden="true" className="size-7" />
          )}
          <ActionButton focusable={focusable} label={t("radar.lanes.menu.openDiff")} shortcut="diff" icon={FileDiff} onClick={() => openLaneDiff(repositoryId, row)} />
          <ActionButton
            focusable={focusable}
            label={t("radar.lanes.action.more", { lane: row.label })}
            icon={Ellipsis}
            aria-haspopup="menu"
            aria-expanded={menuOpen}
            onClick={(event) => {
              const rect = event.currentTarget.getBoundingClientRect();
              openMenuAt(row, rect.right, rect.bottom + 4, "end", event.detail > 0);
            }}
          />
        </span>
      </div>
    );
  };

  return (
    <div data-lane-list="" className="min-w-0">
      <div role="table" aria-label={t("radar.lanes.title")} aria-rowcount={rows.length + 1}>
        <div role="rowgroup">
          <div role="row" className={cn(gridColumns, "min-h-8 px-3 text-[11px] text-muted-foreground @max-xl/radar:sr-only")}>
            <span role="columnheader">
              <span className="sr-only">{t("radar.lanes.column.status")}</span>
            </span>
            <span role="columnheader">{t("radar.lanes.column.lane")}</span>
            <span role="columnheader" className={wideOnly}>
              {t("radar.lanes.column.overlaps")}
            </span>
            <span role="columnheader" className={mediumUp}>
              {t("radar.lanes.column.changes")}
            </span>
            <span role="columnheader" className={mediumUp}>
              {t("radar.lanes.column.base", { base: baseBranch })}
            </span>
            <span role="columnheader" className={wideOnly}>
              {t("radar.lanes.column.active")}
            </span>
            <span role="columnheader">
              <span className="sr-only">{t("radar.lanes.column.actions")}</span>
            </span>
          </div>
        </div>
        <div role="rowgroup">{rows.map(renderRow)}</div>
      </div>
      <DropdownMenu modal={false} open={menu !== null} onOpenChange={(open) => !open && setMenu(null)}>
        <DropdownMenuTrigger asChild>
          <span aria-hidden="true" className="pointer-events-none fixed size-0" style={menu ? { left: menu.left, top: menu.top } : undefined} />
        </DropdownMenuTrigger>
        <DropdownMenuContent
          aria-label={menuRow ? t("radar.lanes.action.more", { lane: menuRow.label }) : undefined}
          align={shownMenu?.align ?? "start"}
          side="bottom"
          sideOffset={0}
          className="min-w-56"
          onCloseAutoFocus={(event) => {
            event.preventDefault();
            const rowId = menu?.rowId ?? activeId;
            const action = afterMenu.current;
            afterMenu.current = null;
            const rowElement = rowId ? rowRefs.current.get(rowId) : undefined;
            if (rowElement) {
              if (menu?.pointer) {
                rowElement.dataset.quietFocus = "";
              }
              rowElement.focus({ preventScroll: true, focusVisible: !menu?.pointer } as FocusOptions);
            }
            action?.();
          }}
        >
          {menuRow && (
            <LaneMenuGroups
              groups={menuGroups(menuRow)}
              shortcutKeys={(item) => (item.shortcut ? laneShortcutKeys(item.shortcut) : undefined)}
              onSelect={(item) => {
                afterMenu.current = item.run;
              }}
            />
          )}
        </DropdownMenuContent>
      </DropdownMenu>
      <DeleteLaneDialog lane={removing} onClose={() => setRemoving(null)} />
      <LinkTaskDialog lane={linking} onClose={() => setLinking(null)} />
      {GitHost && gitRequest && gitEntry && <GitHost key={gitRequest.laneId} entry={gitEntry} request={gitRequest} />}
    </div>
  );
}
