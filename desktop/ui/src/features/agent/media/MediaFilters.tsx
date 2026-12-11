import { Search } from "lucide-react";
import { cn } from "@/lib/utils";
import type { AgentMediaKind, AgentMediaSource } from "../../../api/types/media";
import { allMediaSources, sourceLabel } from "./mediaLabels";

interface MediaFiltersProps {
  search: string;
  kind: AgentMediaKind | null;
  sources: AgentMediaSource[];
  onSearch: (value: string) => void;
  onKind: (kind: AgentMediaKind | null) => void;
  onToggleSource: (source: AgentMediaSource) => void;
  onAllSources: () => void;
}

const pill =
  "min-h-6 cursor-pointer rounded-xs border border-line bg-surface px-2 text-xs text-muted-foreground hover:text-text aria-pressed:border-line-strong aria-pressed:bg-raised aria-pressed:text-text";

const kinds: { label: string; value: AgentMediaKind | null }[] = [
  { label: "All", value: null },
  { label: "Images", value: "Image" },
  { label: "Files", value: "File" }
];

export function MediaFilters({ search, kind, sources, onSearch, onKind, onToggleSource, onAllSources }: MediaFiltersProps) {
  return (
    <div className="grid gap-2">
      <label className="flex min-h-8 items-center gap-2 rounded-sm border border-line-strong bg-surface px-2 focus-within:outline-2 focus-within:outline-ring">
        <Search className="size-3.5 flex-none text-muted-foreground" aria-hidden="true" />
        <span className="sr-only">Search media</span>
        <input
          type="search"
          value={search}
          onChange={(event) => onSearch(event.target.value)}
          placeholder="Search name or path"
          autoCapitalize="none"
          autoCorrect="off"
          spellCheck={false}
          className="min-w-0 flex-1 bg-transparent text-[13px] outline-none"
        />
      </label>
      <div role="group" aria-label="Type" className="flex flex-wrap gap-1">
        {kinds.map((entry) => (
          <button key={entry.label} type="button" aria-pressed={kind === entry.value} onClick={() => onKind(entry.value)} className={pill}>
            {entry.label}
          </button>
        ))}
      </div>
      <div role="group" aria-label="Source" className="flex flex-wrap gap-1">
        <button type="button" aria-pressed={sources.length === 0} onClick={onAllSources} className={pill}>
          Any source
        </button>
        {allMediaSources.map((source) => (
          <button
            key={source}
            type="button"
            aria-pressed={sources.includes(source)}
            onClick={() => onToggleSource(source)}
            className={cn(pill)}
          >
            {sourceLabel(source)}
          </button>
        ))}
      </div>
    </div>
  );
}
