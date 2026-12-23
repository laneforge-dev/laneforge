import { FolderGit2, FolderSearch, ListFilter, Plus } from "lucide-react";
import type { ReactNode } from "react";
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuSeparator, DropdownMenuTrigger } from "@/components/ui/dropdown-menu";
import { StatusDot } from "../../components/StatusDot";
import { laneTone } from "../../domain/lanes/laneModel";
import { laneRoute } from "../../router/route";
import { navigate } from "../../router/useRoute";
import { t } from "@/i18n";
import { PaneStrip, PaneStripButton, PaneStripSeparator } from "../../components/shell/PaneStrip";
import { PaneSearchFlyout } from "../../components/shell/PaneSearchFlyout";
import type { RepositoryLanes } from "../../domain/lanes/laneModel";
import { addRepositoryFromPicker } from "../../domain/repositories/addRepository";
import { scanFolderFromPicker } from "../../domain/repositories/scanFolder";

function repositoryInitials(name: string): string {
  const words = name.split(/[^\p{L}\p{N}]+/u).filter(Boolean);
  const letters = words.length > 1 ? words[0][0] + words[1][0] : (words[0] ?? name).slice(0, 2);
  return letters.toUpperCase();
}

interface RepositoriesStripProps {
  groups: RepositoryLanes[];
  activeRepositoryId: string | null;
  filterLabel: string;
  filtered: boolean;
  filterItems: ReactNode;
  search: ReactNode;
}

export function AddRepositoryMenu({ side, children }: { side: "right" | "top"; children: ReactNode }) {
  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>{children}</DropdownMenuTrigger>
      <DropdownMenuContent side={side} align={side === "right" ? "end" : "start"}>
        <DropdownMenuItem onSelect={() => void addRepositoryFromPicker()}>
          <FolderGit2 />
          {t("repositories.tree.chooseRepository")}
        </DropdownMenuItem>
        <DropdownMenuItem onSelect={() => void scanFolderFromPicker()}>
          <FolderSearch />
          {t("repositories.tree.scanFolder")}
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}

export function RepositoriesStrip({ groups, activeRepositoryId, filterLabel, filtered, filterItems, search }: RepositoriesStripProps) {
  return (
    <PaneStrip
      label={t("repositories.strip.label")}
      footer={
        <AddRepositoryMenu side="right">
          <PaneStripButton label={t("repositories.tree.addRepository")} icon={<Plus strokeWidth={1.8} aria-hidden="true" />} />
        </AddRepositoryMenu>
      }
    >
      <PaneSearchFlyout label={t("repositories.tree.search")}>{search}</PaneSearchFlyout>
      <DropdownMenu>
        <DropdownMenuTrigger asChild>
          <PaneStripButton label={filterLabel} icon={<ListFilter strokeWidth={1.8} aria-hidden="true" />} selected={filtered} />
        </DropdownMenuTrigger>
        <DropdownMenuContent side="right" align="start" sideOffset={10} className="w-48">
          {filterItems}
        </DropdownMenuContent>
      </DropdownMenu>
      {groups.length > 0 && <PaneStripSeparator />}
      {groups.map((group) => {
        const lanes = group.lanes.filter((lane) => !lane.archived);
        const waiting = lanes.filter((lane) => lane.status === "waiting").length;
        const summary =
          waiting > 0
            ? t("repositories.strip.repositoryWaiting", { name: group.repository.name, lanes: lanes.length, waiting })
            : t("repositories.strip.repository", { name: group.repository.name, lanes: lanes.length });
        return (
          <DropdownMenu key={group.repository.id}>
            <DropdownMenuTrigger asChild>
              <PaneStripButton
                label={summary}
                current={group.repository.id === activeRepositoryId ? "true" : undefined}
                badge={waiting > 0}
                data-strip-repository={group.repository.id}
            icon={
              <span
                aria-hidden="true"
                data-initials={repositoryInitials(group.repository.name)}
                className="grid size-6 place-items-center rounded-md bg-soft text-[10px] leading-none font-semibold text-text after:content-[attr(data-initials)]"
              />
            }
              />
            </DropdownMenuTrigger>
            <DropdownMenuContent side="right" align="start" sideOffset={10} className="w-64">
              <DropdownMenuItem onSelect={() => navigate({ name: "repositories", repositoryId: group.repository.id })}>
                <FolderGit2 aria-hidden="true" />
                <span className="min-w-0 truncate font-medium">{group.repository.name}</span>
              </DropdownMenuItem>
              <DropdownMenuSeparator />
              {lanes.length === 0 ? (
                <p className="px-2 py-1.5 text-xs text-muted-foreground">{t("repositories.strip.noLanes")}</p>
              ) : (
                lanes.map((lane) => (
                  <DropdownMenuItem key={lane.id} onSelect={() => navigate(laneRoute(lane.repositoryId, lane.id))}>
                    <StatusDot tone={laneTone(lane.status)} compact />
                    <span className="min-w-0 truncate">{lane.name}</span>
                  </DropdownMenuItem>
                ))
              )}
            </DropdownMenuContent>
          </DropdownMenu>
        );
      })}
    </PaneStrip>
  );
}
