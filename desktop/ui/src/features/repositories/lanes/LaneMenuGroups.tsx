import {
  Archive,
  ArchiveRestore,
  ArrowUpFromLine,
  CircleX,
  Copy,
  FileDiff,
  GitBranch,
  GitCommitHorizontal,
  GitMerge,
  Link,
  MessageSquare,
  Pencil,
  RefreshCw,
  RotateCcw,
  ScanSearch,
  Sparkles,
  Square,
  SquareArrowOutUpRight,
  Trash2,
  Undo2,
  type LucideIcon
} from "lucide-react";
import { DropdownMenuItem, DropdownMenuLabel, DropdownMenuSeparator, DropdownMenuShortcut } from "@/components/ui/dropdown-menu";
import type { LaneMenuGroupModel, LaneMenuItemId, LaneMenuItemModel } from "../../../domain/radar/laneMenu";
import { ShortcutHint } from "../../../components/HeaderAction";

const laneMenuIcons: Record<LaneMenuItemId, LucideIcon> = {
  chat: MessageSquare,
  diff: FileDiff,
  editor: SquareArrowOutUpRight,
  copy: Copy,
  "copy-branch": GitBranch,
  resolve: Sparkles,
  "update-agent": Sparkles,
  check: ScanSearch,
  stop: Square,
  abort: CircleX,
  "update-git": RefreshCw,
  commit: GitCommitHorizontal,
  push: ArrowUpFromLine,
  ship: GitMerge,
  discard: Undo2,
  "cancel-deletion": RotateCcw,
  rename: Pencil,
  link: Link,
  archive: Archive,
  unarchive: ArchiveRestore,
  delete: Trash2
};

export function LaneMenuGroups({
  groups,
  shortcutKeys,
  onSelect
}: {
  groups: LaneMenuGroupModel[];
  shortcutKeys: (item: LaneMenuItemModel) => string[] | undefined;
  onSelect: (item: LaneMenuItemModel) => void;
}) {
  return groups.map((group, index) => (
    <div key={group.id} role="group" aria-label={group.label}>
      {index > 0 && <DropdownMenuSeparator />}
      {group.label && <DropdownMenuLabel className="text-[11px] font-normal text-muted-foreground">{group.label}</DropdownMenuLabel>}
      {group.items.map((item) => {
        const keys = shortcutKeys(item);
        const Icon = laneMenuIcons[item.id];
        return (
          <DropdownMenuItem
            key={item.id}
            data-lane-menu-item={item.id}
            variant={item.destructive ? "destructive" : undefined}
            disabled={item.disabled}
            className={item.detail ? "items-start" : undefined}
            onSelect={() => onSelect(item)}
          >
            <Icon aria-hidden="true" className={item.detail ? "mt-0.5" : undefined} />
            {item.detail ? (
              <span className="grid gap-0.5">
                {item.label}
                <span className="text-[11px] text-muted-foreground">{item.detail}</span>
              </span>
            ) : (
              item.label
            )}
            {keys && (
              <DropdownMenuShortcut>
                <ShortcutHint keys={keys} />
              </DropdownMenuShortcut>
            )}
          </DropdownMenuItem>
        );
      })}
    </div>
  ));
}
