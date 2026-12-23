import { toast } from "sonner";
import { formatProblem, t } from "@/i18n";
import { ApiError } from "../../api/apiError";
import type { LaneGitCommand } from "../laneGit/laneGitRequest";
import { openInEditor } from "../laneGit/laneGitActions";
import type { LaneEntry } from "../lanes/laneModel";
import { archiveBlockReason, canArchiveLane, setLaneArchived } from "../lanes/laneArchive";
import type { LaneRow } from "./laneRows";
import { cancelLaneDeletion } from "../../state/actions";
import {
  canAskAgent,
  checkOverlapsWithAgent,
  copyBranchName,
  copyLanePath,
  openLaneChat,
  openLaneDiff,
  openLaneInEditor,
  resolveWithAgent,
  stopLaneAgent,
  updateWithAgent
} from "./laneRowActions";
import type { LaneShortcut } from "./laneShortcuts";
import { openRenameLane } from "../lanes/renameLane";

export type LaneMenuItemId =
  | "chat"
  | "diff"
  | "editor"
  | "copy"
  | "copy-branch"
  | "resolve"
  | "update-agent"
  | "check"
  | "stop"
  | "abort"
  | "update-git"
  | "commit"
  | "push"
  | "ship"
  | "discard"
  | "cancel-deletion"
  | "rename"
  | "link"
  | "archive"
  | "unarchive"
  | "delete";

export interface LaneMenuItemModel {
  id: LaneMenuItemId;
  label: string;
  shortcut?: LaneShortcut;
  destructive?: boolean;
  disabled?: boolean;
  detail?: string | null;
  run: () => void;
}

export interface LaneMenuGroupModel {
  id: "open" | "agent" | "git" | "manage";
  label?: string;
  items: LaneMenuItemModel[];
}

interface LaneManageActions {
  link: () => void;
  remove: () => void;
  linked?: boolean;
}

interface LaneMenuContext extends LaneManageActions {
  repositoryId: string;
  repositoryPath: string;
  baseBranch: string;
  entry: LaneEntry | undefined;
  canGit: boolean;
  canPush?: boolean;
  requestGit: (command: LaneGitCommand) => void;
}

async function cancelDeletionWithToast(lane: LaneEntry): Promise<void> {
  try {
    await cancelLaneDeletion(lane.repositoryId, lane.id);
  } catch (error) {
    toast.error(error instanceof ApiError ? formatProblem(error) : t("repositories.tree.cancelDeletionFailed"));
  }
}

function copyBranchItems(branch: string | null): LaneMenuItemModel[] {
  return branch ? [{ id: "copy-branch", label: t("radar.lanes.menu.copyBranch"), run: () => void copyBranchName(branch) }] : [];
}

export function laneManageItems(entry: LaneEntry | undefined, actions: LaneManageActions): LaneMenuItemModel[] {
  if (entry?.isMain) {
    return [];
  }

  const deleting = entry?.status === "deleting";
  const archive: LaneMenuItemModel[] = !entry
    ? []
    : deleting
      ? []
      : entry.archived
        ? [{ id: "unarchive", label: t("repositories.tree.unarchiveLane"), run: () => void setLaneArchived(entry, false) }]
        : [
            {
              id: "archive",
              label: t("repositories.tree.archiveLane"),
              disabled: !canArchiveLane(entry),
              detail: archiveBlockReason(entry),
              run: () => void setLaneArchived(entry, true)
            }
          ];

  const rename: LaneMenuItemModel[] = entry?.radarLane && !deleting
    ? [{ id: "rename", label: t("radar.lanes.menu.rename"), run: () => openRenameLane({ repositoryId: entry.repositoryId, laneId: entry.id, name: entry.name, branch: entry.branch }) }]
    : [];

  return [
    ...rename,
    ...(entry && deleting ? [{ id: "cancel-deletion" as const, label: t("repositories.tree.cancelDeletion"), run: () => void cancelDeletionWithToast(entry) }] : []),
    ...(deleting ? [] : [{ id: "link" as const, label: t(actions.linked ? "radar.lanes.menu.changeLink" : "radar.lanes.menu.link"), run: actions.link }]),
    ...archive,
    ...(deleting ? [] : [{ id: "delete" as const, label: t("radar.lanes.menu.delete"), shortcut: "delete" as const, destructive: true, run: actions.remove }])
  ];
}

export function laneEntryMenuGroups(entry: LaneEntry, actions: LaneManageActions): LaneMenuGroupModel[] {
  const path = entry.radarLane?.worktreePath ?? null;
  const manage = laneManageItems(entry, actions);
  return [
    {
      id: "open",
      items: [
        { id: "editor", label: t("radar.lanes.menu.openEditor"), shortcut: "editor", run: () => void openInEditor(entry.repositoryId, entry.id) },
        ...(path ? [{ id: "copy" as const, label: t("radar.lanes.menu.copyPath"), shortcut: "copyPath" as const, run: () => void copyLanePath(path) }] : []),
        ...copyBranchItems(entry.isMain ? null : entry.branch)
      ]
    },
    ...(manage.length > 0 ? [{ id: "manage" as const, items: manage }] : [])
  ];
}

export function laneMenuGroups(row: LaneRow, context: LaneMenuContext): LaneMenuGroupModel[] {
  const { repositoryId, baseBranch, entry, requestGit } = context;
  const agent = !row.model.isMain && canAskAgent(entry) ? entry : null;
  const working = row.status === "working";
  const path = row.model.lane.worktreePath ?? (row.model.isMain ? context.repositoryPath : null);
  const groups: LaneMenuGroupModel[] = [
    {
      id: "open",
      items: [
        { id: "chat", label: t("radar.lanes.menu.openChat"), shortcut: "open", run: () => openLaneChat(repositoryId, row) },
        { id: "diff", label: t("radar.lanes.menu.openDiff"), shortcut: "diff", run: () => openLaneDiff(repositoryId, row) },
        { id: "editor", label: t("radar.lanes.menu.openEditor"), shortcut: "editor", run: () => void openLaneInEditor(repositoryId, row) },
        ...(path ? [{ id: "copy" as const, label: t("radar.lanes.menu.copyPath"), shortcut: "copyPath" as const, run: () => void copyLanePath(path) }] : []),
        ...copyBranchItems(row.model.isMain ? null : row.model.lane.branch)
      ]
    }
  ];

  const gitMenu = context.canGit && !row.model.isMain;
  const check: LaneMenuItemModel | null =
    agent && !working && row.partners.length > 0 ? { id: "check", label: t("radar.lanes.menu.check"), run: () => void checkOverlapsWithAgent(row, agent) } : null;

  if (agent) {
    const items: LaneMenuItemModel[] = [];
    if ((row.merging || row.baseConflict) && !working) {
      items.push({ id: "resolve", label: t("radar.lanes.menu.resolve"), shortcut: "resolve", run: () => resolveWithAgent(repositoryId, row, agent) });
    }
    if (!context.canGit && !row.merging && !working && row.behindBy > 0) {
      items.push({ id: "update-agent", label: t("radar.lanes.menu.updateFrom", { base: baseBranch }), run: () => void updateWithAgent(row, agent) });
    }
    if (check && !gitMenu) {
      items.push(check);
    }
    if (working) {
      items.push({ id: "stop", label: t("radar.lanes.menu.stop"), run: () => void stopLaneAgent(row) });
    }
    if (items.length > 0) {
      groups.push({ id: "agent", label: t("radar.lanes.menu.agent"), items });
    }
  }

  if (gitMenu) {
    const items: LaneMenuItemModel[] = [];
    if (row.merging) {
      items.push({ id: "abort", label: t("radar.lanes.menu.abort"), destructive: true, run: () => requestGit("abort") });
    } else if (!working) {
      if (row.behindBy > 0) {
        items.push({ id: "update-git", label: t("radar.lanes.menu.updateFrom", { base: baseBranch }), run: () => requestGit("update") });
      }
      if (row.model.lane.hasUncommittedChanges) {
        items.push({ id: "commit", label: t("radar.lanes.menu.commit"), run: () => requestGit("commit") });
      }
      if (row.aheadBy > 0 && context.canPush !== false) {
        items.push({ id: "push", label: t("radar.lanes.menu.push"), run: () => requestGit("push") });
      }
      if (row.changes.kind !== "none" || row.aheadBy > 0) {
        items.push({ id: "ship", label: t(context.canPush === false ? "radar.lanes.menu.mergeLocally" : "radar.lanes.menu.ship"), run: () => requestGit("ship") });
      }
      if (check) {
        items.push(check);
      }
    }
    if (items.length > 0) {
      groups.push({ id: "git", label: t("radar.lanes.menu.git"), items });
    }
  }

  if (!row.model.isMain) {
    const items = laneManageItems(entry, { ...context, linked: row.taskKeys.length > 0 });
    if (items.length > 0) {
      groups.push({ id: "manage", items });
    }
  }

  return groups;
}

export const lanePageCoveredItems: ReadonlySet<LaneMenuItemId> = new Set<LaneMenuItemId>(["chat", "diff"]);

export interface LaneDiscardAction {
  disabled: boolean;
  request: () => void;
}

export function lanePageGroups(groups: LaneMenuGroupModel[], discard: LaneDiscardAction | null): LaneMenuGroupModel[] {
  const visible = groups
    .map((group) => ({ ...group, items: group.items.filter((item) => !lanePageCoveredItems.has(item.id)) }))
    .filter((group) => group.items.length > 0);
  if (!discard) {
    return visible;
  }

  if (discard.disabled) {
    return visible;
  }

  const item: LaneMenuItemModel = { id: "discard", label: t("repositories.lane.git.discard.menu"), run: discard.request };
  if (visible.some((group) => group.id === "git")) {
    return visible.map((group) => (group.id === "git" ? { ...group, items: [...group.items, item] } : group));
  }

  const git: LaneMenuGroupModel = { id: "git", label: t("radar.lanes.menu.git"), items: [item] };
  const manage = visible.findIndex((group) => group.id === "manage");
  return manage < 0 ? [...visible, git] : [...visible.slice(0, manage), git, ...visible.slice(manage)];
}
