import { useMemo, useState } from "react";
import { Input } from "@/components/ui/input";

interface ConflictFileListProps {
  paths: string[];
}

const pathOrder = new Intl.Collator(undefined, { numeric: true, sensitivity: "base" });

export function ConflictFileList({ paths }: ConflictFileListProps) {
  const [query, setQuery] = useState("");
  const sorted = useMemo(() => [...paths].sort(pathOrder.compare), [paths]);
  const needle = query.trim().toLowerCase();
  const shown = needle ? sorted.filter((path) => path.toLowerCase().includes(needle)) : sorted;

  return (
    <div className="grid min-w-0 gap-2">
      <div className="flex items-center gap-3">
        <Input
          type="search"
          aria-label="Search files"
          placeholder="Search files"
          value={query}
          onChange={(event) => setQuery(event.target.value)}
          className="min-h-8 max-w-[320px] bg-surface py-1"
        />
        <small className="whitespace-nowrap text-muted-foreground tabular-nums" aria-live="polite">
          {needle ? `${shown.length} of ${sorted.length} files` : `${sorted.length} ${sorted.length === 1 ? "file" : "files"}`}
        </small>
      </div>
      {shown.length === 0 ? (
        <p className="px-2 py-1.5 text-xs text-muted-foreground">No files match</p>
      ) : (
        <ul
          aria-label="Shared files"
          tabIndex={0}
          className="m-0 max-h-[calc(10*26px+8px)] list-none overflow-y-auto rounded-[6px] border border-line bg-raised p-1"
          data-conflict-files=""
        >
          {shown.map((path) => (
            <li key={path} title={path} className="flex h-[26px] min-w-0 items-center rounded-[4px] px-2 hover:bg-surface">
              <code className="block min-w-0 truncate text-left text-xs [direction:rtl]">
                <bdi dir="ltr">{path}</bdi>
              </code>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
