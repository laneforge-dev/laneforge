import { useEffect, useMemo, useRef, useState } from "react";
import { useFlipList } from "@/lib/motion";
import type { ChangedFile } from "../../api/types/radar";
import { ListChecks, ListX } from "lucide-react";
import { IconAction } from "@/components/IconAction";
import { t } from "@/i18n";
import { DiffFolder, type FileChecks } from "./DiffFolder";
import { SearchField } from "../../components/SearchField";
import { ancestorPaths, buildFileTree } from "./fileTree";
import type { OverlappingFiles } from "../../domain/radar/overlappingFiles";

const noneCollapsed = new Set<string>();

interface DiffFileListProps {
  files: ChangedFile[];
  selected: string | null;
  overlapping: OverlappingFiles;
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
  const list = useRef<HTMLUListElement>(null);
  useFlipList(list, needle);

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
          <IconAction
            label={t("diff.selectAll")}
            disabled={checks.disabled || visible.length === 0}
            onClick={() => checks.onCheck(visible.map((file) => file.path), true)}
          >
            <ListChecks aria-hidden="true" />
          </IconAction>
          <IconAction
            label={t("diff.deselectAll")}
            disabled={checks.disabled || visible.length === 0}
            onClick={() => checks.onCheck(visible.map((file) => file.path), false)}
          >
            <ListX aria-hidden="true" />
          </IconAction>
          <span className="ml-auto text-xs text-muted-foreground">
            {t("diff.selectedCount", { checked: checks.checked.size, total: files.length })}
          </span>
        </div>
      )}
      {visible.length === 0 ? (
        <p className="px-2 py-3 text-xs text-muted-foreground">{t("diff.noMatch", { query: query.trim() })}</p>
      ) : (
        <ul ref={list} className="-mx-1 my-0 min-h-0 flex-1 list-none overflow-y-auto px-1 py-0.5" aria-label={t("diff.changedFiles")}>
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
