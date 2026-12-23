import { ListFilter, Search, X } from "lucide-react";
import { ClearFiltersButton } from "@/components/filters/ClearFiltersButton";
import { FilterChip } from "@/components/filters/FilterChip";
import { FilterMenuFooter } from "@/components/filters/FilterMenuFooter";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuCheckboxItem,
  DropdownMenuContent,
  DropdownMenuSub,
  DropdownMenuSubContent,
  DropdownMenuSubTrigger,
  DropdownMenuTrigger
} from "@/components/ui/dropdown-menu";
import type { KeyboardEvent, RefObject } from "react";
import { Input } from "@/components/ui/input";
import { Kbd } from "@/components/ui/kbd";
import { t, type MessageKey } from "@/i18n";
import { clearOrBlurOnEscape } from "../../components/SearchField";
import { searchShortcut, useSearchShortcut } from "../../components/keyboard/useSearchShortcut";
import { keyLabel } from "../../lib/keys";
import { laneStateFilters, noLaneStateFilter, toggleLaneState, type LaneStateFilter } from "./laneFilter";

interface LaneFilterBarProps {
  filter: ReadonlySet<LaneStateFilter>;
  counts: Record<LaneStateFilter, number> | null;
  query: string;
  inputRef: RefObject<HTMLInputElement | null>;
  onFilterChange: (filter: ReadonlySet<LaneStateFilter>) => void;
  onQueryChange: (query: string) => void;
}

const filterLabels: Record<LaneStateFilter, MessageKey> = {
  "needs-you": "cockpit.filter.needsYou",
  running: "cockpit.filter.running",
  review: "cockpit.filter.review",
  ready: "cockpit.filter.ready"
};

export function LaneFilterBar({ filter, counts, query, inputRef, onFilterChange, onQueryChange }: LaneFilterBarProps) {
  useSearchShortcut(inputRef, { primary: true });

  const onKeyDown = (event: KeyboardEvent<HTMLInputElement>) => {
    if (event.key === "Escape") {
      clearOrBlurOnEscape(event, query, onQueryChange);
    } else if (event.key === "Enter" || event.key === "ArrowDown") {
      event.currentTarget.blur();
    }
  };

  return (
    <div className="flex flex-none items-center gap-3 px-6 py-2.5 max-[720px]:px-3.5">
      <div className="flex min-w-0 flex-wrap items-center gap-2" role="group" aria-label={t("cockpit.filter.label")}>
        <DropdownMenu>
          <DropdownMenuTrigger asChild>
            <Button variant="ghost" size="sm">
              <ListFilter aria-hidden="true" />
              <span className="sr-only">{filter.size > 0 ? t("radar.filter.buttonActive", { count: filter.size }) : t("radar.filter.button")}</span>
              <span aria-hidden="true">{t("radar.filter.button")}</span>
              {filter.size > 0 && (
                <span aria-hidden="true" className="rounded-md bg-raised px-1 tabular-nums text-text">
                  {filter.size}
                </span>
              )}
            </Button>
          </DropdownMenuTrigger>
          <DropdownMenuContent align="start" className="w-52">
            <DropdownMenuSub>
              <DropdownMenuSubTrigger>{t("radar.filter.status")}</DropdownMenuSubTrigger>
              <DropdownMenuSubContent className="w-52">
                {laneStateFilters.map((value) => (
                  <DropdownMenuCheckboxItem
                    key={value}
                    checked={filter.has(value)}
                    onSelect={(event) => event.preventDefault()}
                    onCheckedChange={() => onFilterChange(toggleLaneState(filter, value))}
                  >
                    <span className="flex-1">{t(filterLabels[value])}</span>
                    {counts && <span className="text-xs text-muted-foreground tabular-nums">{counts[value]}</span>}
                  </DropdownMenuCheckboxItem>
                ))}
                <FilterMenuFooter active={filter.size > 0} onClear={() => onFilterChange(noLaneStateFilter)} />
              </DropdownMenuSubContent>
            </DropdownMenuSub>
          </DropdownMenuContent>
        </DropdownMenu>
        {filter.size > 0 && <StatusChip filter={filter} onFilterChange={onFilterChange} />}
        <ClearFiltersButton count={filter.size} onClear={() => onFilterChange(noLaneStateFilter)} />
      </div>
      <span className="relative ml-auto w-36 min-w-24 shrink">
        <Search aria-hidden="true" className="pointer-events-none absolute top-1/2 left-2 size-3.5 -translate-y-1/2 text-muted-foreground" />
        <Input
          ref={inputRef}
          type="search"
          aria-label={t("cockpit.filter.query")}
          placeholder={t("cockpit.filter.query")}
          value={query}
          onChange={(event) => onQueryChange(event.target.value)}
          onKeyDown={onKeyDown}
          className="h-7 min-h-7 w-full pr-9 pl-7 text-[12.5px] [&::-webkit-search-cancel-button]:appearance-none"
        />
        {query ? (
          <Button
            type="button"
            variant="ghost"
            size="icon-xs"
            aria-label={t("common.clearSearch")}
            className="absolute top-1/2 right-0.5 -translate-y-1/2"
            onClick={() => {
              onQueryChange("");
              inputRef.current?.focus();
            }}
          >
            <X aria-hidden="true" />
          </Button>
        ) : (
          <Kbd className="absolute top-1/2 right-1.5 -translate-y-1/2">{keyLabel(searchShortcut)}</Kbd>
        )}
      </span>
    </div>
  );
}

function StatusChip({ filter, onFilterChange }: { filter: ReadonlySet<LaneStateFilter>; onFilterChange: (filter: ReadonlySet<LaneStateFilter>) => void }) {
  const values = laneStateFilters.filter((value) => filter.has(value)).map((value) => t(filterLabels[value]));
  const label = t("radar.filter.chip", { dimension: t("radar.filter.status"), values: values.join(", ") });
  return <FilterChip label={label} onRemove={() => onFilterChange(noLaneStateFilter)} />;
}
