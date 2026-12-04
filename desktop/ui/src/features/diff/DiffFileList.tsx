import { useEffect, useMemo, useState } from "react";
import type { ChangedFile } from "../../api/types/radar";
import { DiffFolder } from "./DiffFolder";
import { SearchField } from "../../components/SearchField";
import { ancestorPaths, buildFileTree } from "./fileTree";

const noneCollapsed = new Set<string>();

interface DiffFileListProps {
  files: ChangedFile[];
  selected: string | null;
  overlapping: Set<string>;
  onSelect: (path: string) => void;
}

export function DiffFileList({ files, selected, overlapping, onSelect }: DiffFileListProps) {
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
    <div className="grid content-start gap-2">
      <SearchField value={query} onChange={setQuery} className="w-full" />
      {visible.length === 0 ? (
        <p className="px-2 py-3 text-xs text-muted-foreground">No files match “{query.trim()}”.</p>
      ) : (
        <ul className="m-0 list-none p-0" aria-label="Changed files">
          <DiffFolder
            folder={tree}
            depth={0}
            selected={selected}
            overlapping={overlapping}
            collapsed={needle === "" ? collapsed : noneCollapsed}
            onToggle={toggle}
            onSelect={onSelect}
            query={query}
          />
        </ul>
      )}
    </div>
  );
}
