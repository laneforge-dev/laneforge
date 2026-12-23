import { Command } from "cmdk";
import { GitBranch } from "lucide-react";
import { SearchFieldFrame, searchInputClass } from "@/components/SearchField";
import { t } from "@/i18n";
import { usePane } from "../../components/shell/paneContext";
import { matchesLane, type RepositoryLanes } from "../../domain/lanes/laneModel";
import { laneRoute } from "../../router/route";
import { navigate } from "../../router/useRoute";

const maxResults = 50;

const itemClass =
  "flex min-h-8 w-full cursor-pointer items-center gap-2.5 rounded-sm px-2 py-1 text-left text-[13px] data-[selected=true]:active-row [&_svg]:size-3.5 [&_svg]:shrink-0 [&_svg]:text-muted-foreground";
const groupClass =
  "[&_[cmdk-group-heading]]:px-2 [&_[cmdk-group-heading]]:pt-2 [&_[cmdk-group-heading]]:pb-1 [&_[cmdk-group-heading]]:text-[11px] [&_[cmdk-group-heading]]:font-medium [&_[cmdk-group-heading]]:text-muted-foreground";

interface RepositorySearchFlyoutProps {
  groups: RepositoryLanes[];
  query: string;
  onQuery: (value: string) => void;
  showArchived: boolean;
}

function matchingGroups(groups: RepositoryLanes[], query: string, showArchived: boolean) {
  const needle = query.trim().toLowerCase();
  let left = maxResults;
  return groups
    .map((group) => {
      const nameMatches = needle !== "" && group.repository.name.toLowerCase().includes(needle);
      const lanes = group.lanes.filter((lane) => (showArchived || !lane.archived) && (nameMatches || matchesLane(lane, query))).slice(0, Math.max(left, 0));
      left -= lanes.length;
      return { group, lanes };
    })
    .filter(({ lanes }) => lanes.length > 0);
}

export function RepositorySearchFlyout({ groups, query, onQuery, showArchived }: RepositorySearchFlyoutProps) {
  const { setSearchOpen } = usePane();
  const results = matchingGroups(groups, query, showArchived);

  return (
    <Command label={t("repositories.tree.search")} shouldFilter={false} loop vimBindings={false} className="grid gap-1">
      <SearchFieldFrame className="w-full px-2.5">
        <Command.Input value={query} onValueChange={onQuery} placeholder={t("repositories.tree.searchPlaceholder")} aria-label={t("repositories.tree.search")} className={searchInputClass} />
      </SearchFieldFrame>
      <Command.List className="max-h-[360px] overflow-y-auto">
        <Command.Empty className="px-2 py-3 text-xs text-muted-foreground">{t("repositories.tree.noMatch")}</Command.Empty>
        {results.map(({ group, lanes }) => (
          <Command.Group key={group.repository.id} heading={group.repository.name} className={groupClass}>
            {lanes.map((lane) => (
              <Command.Item
                key={`${lane.repositoryId}/${lane.id}`}
                value={`${lane.repositoryId}/${lane.id}`}
                className={itemClass}
                onSelect={() => {
                  setSearchOpen(false);
                  onQuery("");
                  navigate(laneRoute(lane.repositoryId, lane.id));
                }}
              >
                <GitBranch aria-hidden="true" />
                <span className="min-w-0 truncate">{lane.name}</span>
                {!lane.isMain && lane.branch && <span className="ml-auto min-w-0 truncate font-mono text-[11px] text-muted-foreground">{lane.branch}</span>}
              </Command.Item>
            ))}
          </Command.Group>
        ))}
      </Command.List>
    </Command>
  );
}
