import { ListFilter } from "lucide-react";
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
import { t, type MessageKey } from "@/i18n";
import { useAgentLabel } from "../../../domain/agentCatalog/agentCatalogStore";
import {
  activeFilterCount,
  emptyRadarFilter,
  laneRiskFilters,
  laneStatusFilters,
  toggleFilterValue,
  type LaneRiskFilter,
  type LaneStatusFilter,
  type RadarFilter,
  type RadarFilterDimension
} from "./radarFilter";

interface RadarFilterMenuProps {
  filter: RadarFilter;
  agentIds: string[];
  onChange: (filter: RadarFilter) => void;
}

const statusLabels: Record<LaneStatusFilter, MessageKey> = {
  needsYou: "radar.filter.status.needsYou",
  running: "radar.filter.status.running",
  idle: "radar.filter.status.idle",
  noAgent: "radar.filter.status.noAgent"
};

const riskLabels: Record<LaneRiskFilter, MessageKey> = {
  high: "radar.filter.risk.high",
  low: "radar.filter.risk.low",
  clear: "radar.filter.risk.clear"
};

const dimensionLabels: Record<RadarFilterDimension, MessageKey> = {
  statuses: "radar.filter.status",
  agents: "radar.filter.agent",
  risks: "radar.filter.risk"
};

interface FilterOption {
  value: string;
  label: string;
}

export function RadarFilterMenu({ filter, agentIds, onChange }: RadarFilterMenuProps) {
  const agentLabel = useAgentLabel();
  const options: Record<RadarFilterDimension, FilterOption[]> = {
    statuses: laneStatusFilters.map((value) => ({ value, label: t(statusLabels[value]) })),
    agents: agentIds.map((value) => ({ value, label: agentLabel(value) })),
    risks: laneRiskFilters.map((value) => ({ value, label: t(riskLabels[value]) }))
  };
  const dimensions: RadarFilterDimension[] = agentIds.length > 0 ? ["statuses", "agents", "risks"] : ["statuses", "risks"];
  const count = activeFilterCount(filter);
  const chosen = (dimension: RadarFilterDimension) => filter[dimension] as ReadonlySet<string>;

  return (
    <div className="flex min-w-0 flex-wrap items-center gap-2" role="group" aria-label={t("radar.filter.label")}>
      <DropdownMenu>
        <DropdownMenuTrigger asChild>
          <Button variant="ghost" size="sm">
            <ListFilter aria-hidden="true" />
            <span className="sr-only">{count > 0 ? t("radar.filter.buttonActive", { count }) : t("radar.filter.button")}</span>
            <span aria-hidden="true">{t("radar.filter.button")}</span>
            {count > 0 && (
              <span aria-hidden="true" className="rounded-md bg-raised px-1 tabular-nums text-text">
                {count}
              </span>
            )}
          </Button>
        </DropdownMenuTrigger>
        <DropdownMenuContent align="start" className="w-52">
          {dimensions.map((dimension) => (
            <DropdownMenuSub key={dimension}>
              <DropdownMenuSubTrigger>{t(dimensionLabels[dimension])}</DropdownMenuSubTrigger>
              <DropdownMenuSubContent className="w-48">
                {options[dimension].map((option) => (
                  <DropdownMenuCheckboxItem
                    key={option.value}
                    checked={chosen(dimension).has(option.value)}
                    onSelect={(event) => event.preventDefault()}
                    onCheckedChange={() => onChange(toggleFilterValue(filter, dimension, option.value))}
                  >
                    {option.label}
                  </DropdownMenuCheckboxItem>
                ))}
                <FilterMenuFooter active={chosen(dimension).size > 0} onClear={() => onChange({ ...filter, [dimension]: new Set() })} />
              </DropdownMenuSubContent>
            </DropdownMenuSub>
          ))}
        </DropdownMenuContent>
      </DropdownMenu>
      {dimensions
        .filter((dimension) => chosen(dimension).size > 0)
        .map((dimension) => {
          const values = options[dimension].filter((option) => chosen(dimension).has(option.value)).map((option) => option.label);
          const label = t("radar.filter.chip", { dimension: t(dimensionLabels[dimension]), values: values.join(", ") });
          return <FilterChip key={dimension} label={label} onRemove={() => onChange({ ...filter, [dimension]: new Set() })} />;
        })}
      <ClearFiltersButton count={count} onClear={() => onChange(emptyRadarFilter)} />
    </div>
  );
}
