import { Fragment, useRef, useState, type ReactNode } from "react";
import { Archive, Ellipsis, FolderMinus, Import, Plus, Trash2, type LucideIcon } from "lucide-react";
import { t } from "@/i18n";
import { Button } from "@/components/ui/button";
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuSeparator, DropdownMenuTrigger } from "@/components/ui/dropdown-menu";
import type { Repository } from "../../api/types/repositories";
import { Hint } from "../../components/Hint";
import { RemoveRepositoryDialog } from "../../components/repositories/RemoveRepositoryDialog";
import type { RailMenuItem } from "../../components/shell/RailItemMenu";
import type { RepositoryLanes } from "../../domain/lanes/laneModel";
import { openNewLane } from "../../domain/lanes/newLane";
import { openImportSessions } from "../../domain/repositories/importSessions";
import { archivableLanes, deletableLanes, RepositoryLanesDialog, type RepositoryLanesAction } from "./RepositoryLanesDialogs";

type RepositoryMenuItemId = "new-lane" | "import-sessions" | "archive-all" | "delete-all" | "remove";

interface RepositoryMenuItem extends RailMenuItem {
  id: RepositoryMenuItemId;
  icon: LucideIcon;
}

interface RepositoryMenuActions {
  archiveAll: () => void;
  deleteAll: () => void;
  remove: () => void;
}

export function repositoryMenuItems(group: RepositoryLanes, actions: RepositoryMenuActions): RepositoryMenuItem[] {
  const repositoryId = group.repository.id;
  return [
    { id: "new-lane", icon: Plus, label: t("radar.header.newLane"), onSelect: () => openNewLane(repositoryId) },
    { id: "import-sessions", icon: Import, label: t("repositories.tree.importSessions"), onSelect: () => openImportSessions(repositoryId) },
    ...(archivableLanes(group).length > 0 ? [{ id: "archive-all" as const, icon: Archive, label: t("repositories.tree.archiveAll"), onSelect: actions.archiveAll }] : []),
    ...(deletableLanes(group).length > 0 ? [{ id: "delete-all" as const, icon: Trash2, label: t("repositories.tree.deleteAll"), destructive: true, onSelect: actions.deleteAll }] : []),
    { id: "remove", icon: FolderMinus, label: t("repositories.tree.removeRepository"), destructive: true, onSelect: actions.remove }
  ];
}

export interface RepositoryActions {
  items: (group: RepositoryLanes) => RepositoryMenuItem[];
  dialogs: ReactNode;
}

export function useRepositoryActions(): RepositoryActions {
  const [lanesAction, setLanesAction] = useState<RepositoryLanesAction | null>(null);
  const [removing, setRemoving] = useState<Repository | null>(null);
  return {
    items: (group) =>
      repositoryMenuItems(group, {
        archiveAll: () => setLanesAction({ kind: "archive", group }),
        deleteAll: () => setLanesAction({ kind: "delete", group }),
        remove: () => setRemoving(group.repository)
      }),
    dialogs: (
      <>
        <RepositoryLanesDialog action={lanesAction} onClose={() => setLanesAction(null)} />
        <RemoveRepositoryDialog repository={removing} onClose={() => setRemoving(null)} />
      </>
    )
  };
}

export function RepositoryActionsMenu({ group }: { group: RepositoryLanes }) {
  const actions = useRepositoryActions();
  const afterClose = useRef<(() => void) | null>(null);
  const label = t("tree.moreActions", { label: group.repository.name });
  return (
    <>
      <DropdownMenu>
        <Hint label={label}>
          <DropdownMenuTrigger asChild>
            <Button size="icon-sm" variant="ghost" aria-label={label}>
              <Ellipsis aria-hidden="true" />
            </Button>
          </DropdownMenuTrigger>
        </Hint>
        <DropdownMenuContent
          align="end"
          onCloseAutoFocus={(event) => {
            const action = afterClose.current;
            if (action) {
              afterClose.current = null;
              event.preventDefault();
              action();
            }
          }}
        >
          {actions.items(group).map((item, index, items) => (
            <Fragment key={item.id}>
              {item.destructive && !items[index - 1]?.destructive && index > 0 && <DropdownMenuSeparator />}
              <DropdownMenuItem
                variant={item.destructive ? "destructive" : undefined}
                onSelect={() => {
                  afterClose.current = item.onSelect;
                }}
              >
                <item.icon aria-hidden="true" />
                {item.label}
              </DropdownMenuItem>
            </Fragment>
          ))}
        </DropdownMenuContent>
      </DropdownMenu>
      {actions.dialogs}
    </>
  );
}
