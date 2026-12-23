import { ListFilter } from "lucide-react";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuCheckboxItem,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger
} from "@/components/ui/dropdown-menu";
import { Input } from "@/components/ui/input";
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip";
import { t, type MessageKey } from "@/i18n";
import type { AgentMediaKind, AgentMediaSource } from "../../../api/types/media";
import { allMediaSources, sourceLabel } from "./mediaLabels";

interface MediaFiltersProps {
  search: string;
  kind: AgentMediaKind | null;
  sources: AgentMediaSource[];
  onSearch: (value: string) => void;
  onKind: (kind: AgentMediaKind | null) => void;
  onToggleSource: (source: AgentMediaSource) => void;
  onClear: () => void;
}

const allKinds = "all";

const kinds: { label: MessageKey; value: AgentMediaKind | typeof allKinds }[] = [
  { label: "agent.media.kind.all", value: allKinds },
  { label: "agent.media.kind.images", value: "Image" },
  { label: "agent.media.kind.files", value: "File" }
];

const itemClass = "min-h-7 py-1 text-[12px]";
const radioItemClass = `${itemClass} before:pointer-events-none before:absolute before:left-2 before:size-3.5 before:rounded-full before:border before:border-divider before:content-[""]`;

export function MediaFilters({ search, kind, sources, onSearch, onKind, onToggleSource, onClear }: MediaFiltersProps) {
  const active = kind !== null || sources.length > 0;
  const label = t(active ? "agent.media.filterActive" : "agent.media.filter");
  return (
    <div className="flex items-center gap-1.5">
      <Input
        type="search"
        aria-label={t("agent.media.search")}
        placeholder={t("agent.media.searchPlaceholder")}
        value={search}
        onChange={(event) => onSearch(event.target.value)}
        className="min-h-8 min-w-0 flex-1 bg-surface py-1"
      />
      <DropdownMenu modal={false}>
        <Tooltip>
          <TooltipTrigger asChild>
            <DropdownMenuTrigger asChild>
              <Button variant={active ? "selected" : "ghost"} size="icon-sm" aria-label={label}>
                <ListFilter aria-hidden="true" />
              </Button>
            </DropdownMenuTrigger>
          </TooltipTrigger>
          <TooltipContent>{label}</TooltipContent>
        </Tooltip>
        <DropdownMenuContent align="end" className="w-48">
          <DropdownMenuLabel>{t("agent.media.typeGroup")}</DropdownMenuLabel>
          <DropdownMenuRadioGroup value={kind ?? allKinds} onValueChange={(value) => onKind(value === allKinds ? null : (value as AgentMediaKind))}>
            {kinds.map((entry) => (
              <DropdownMenuRadioItem key={entry.value} value={entry.value} className={radioItemClass} data-radio-marker="" onSelect={(event) => event.preventDefault()}>
                {t(entry.label)}
              </DropdownMenuRadioItem>
            ))}
          </DropdownMenuRadioGroup>
          <DropdownMenuSeparator />
          <DropdownMenuLabel>{t("agent.media.sourceGroup")}</DropdownMenuLabel>
          {allMediaSources.map((source) => (
            <DropdownMenuCheckboxItem
              key={source}
              checked={sources.includes(source)}
              className={itemClass}
              onSelect={(event) => event.preventDefault()}
              onCheckedChange={() => onToggleSource(source)}
            >
              {sourceLabel(source)}
            </DropdownMenuCheckboxItem>
          ))}
          <DropdownMenuSeparator />
          <DropdownMenuItem disabled={!active} onSelect={onClear} className={`${itemClass} text-muted-foreground`}>
            {t("agent.media.clearFilters")}
          </DropdownMenuItem>
        </DropdownMenuContent>
      </DropdownMenu>
    </div>
  );
}
