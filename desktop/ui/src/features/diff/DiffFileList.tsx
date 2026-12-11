import { useEffect, useMemo, useState } from "react";
import type { ChangedFile } from "../../api/types/radar";
import { Button } from "@/components/ui/button";
import { DiffFolder, type FileChecks } from "./DiffFolder";
import { SearchField } from "../../components/SearchField";
import { ancestorPaths, buildFileTree } from "./fileTree";

const noneCollapsed = new Set<string>();

interface DiffFileListProps {
  files: ChangedFile[];
  selected: string | null;
  overlapping: Set<string>;
  onSelect: (path: string) => void;
  onDiscard?: (path: string) => void;
  checks?: FileChecks;
}

export function DiffFileList({ files, selected, overlapping, onSelect, onDiscard, checks }: DiffFileListProps) {
  const [query, setQuery] = useState("");
  const needle = query.trim().toLowerCase();
  const visible = useMemo(
    () => (needle === "" ? files : files.filter((file) => file.path.toLowerCase().includes(needle))),
    [files, needle]
  );
  const tree = useMemo(() => buildFileTree(visible), [visible]);
  const [collapsed, setCollapsed] = useState<Set<string>>(() => new Set());

  useEffect(() => {
    const ancestors = ancestorPaths(selected);
    setCollapsed((current) =>
      ancestors.some((path) => current.has(path)) ? new Set([...current].filter((path) => !ancestors.includes(path))) : current
    );
  }, [selected]);

  const toggle = (path: string) =>
    setCollapsed((current) => {
      const next = new Set(current);
      if (!next.delete(path)) {
        next.add(path);
      }
      return next;
    });

  return (
    <div className="flex min-h-0 flex-col gap-2">
      <SearchField value={query} onChange={setQuery} className="w-full flex-none" />
      {checks && (
        <div className="flex flex-none items-center gap-1">
          <Button
            type="button"
            variant="ghost"
            size="sm"
            disabled={checks.disabled || visible.length === 0}
            onClick={() => checks.onCheck(visible.map((file) => file.path), true)}
          >
            Select all
          </Button>
          <Button
            type="button"
            variant="ghost"
            size="sm"
            disabled={checks.disabled || visible.length === 0}
            onClick={() => checks.onCheck(visible.map((file) => file.path), false)}
          >
            Deselect all
          </Button>
          <span className="ml-auto text-xs text-muted-foreground">
            {checks.checked.size} of {files.length} selected
          </span>
        </div>
      )}
      {visible.length === 0 ? (
        <p className="px-2 py-3 text-xs text-muted-foreground">No files match “{query.trim()}”.</p>
      ) : (
        <ul className="-mx-1 my-0 min-h-0 flex-1 list-none overflow-y-auto px-1 py-0.5" aria-label="Changed files">
          <DiffFolder
            folder={tree}
            depth={0}
            selected={selected}
            overlapping={overlapping}
            collapsed={needle === "" ? collapsed : noneCollapsed}
            onToggle={toggle}
            onSelect={onSelect}
            onDiscard={onDiscard}
            checks={checks}
            query={query}
          />
        </ul>
      )}
    </div>
  );
}
