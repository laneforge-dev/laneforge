import type { ReactNode } from "react";
import type { ChangedFile } from "../../api/types/radar";
import { FileIcon } from "../../components/FileIcon";
import { HighlightedText } from "../../components/HighlightedText";
import { FolderIcon } from "../../components/FolderIcon";
import { ChevronRight, TriangleAlert, Undo2 } from "lucide-react";
import { cn } from "@/lib/utils";
import { changeLetter } from "../radar/workspaceRadar";
import { fileName, type FileTreeFolder } from "./fileTree";
import { FolderCheckbox } from "./FolderCheckbox";

export interface FileChecks {
  checked: Set<string>;
  onCheck: (paths: string[], checked: boolean) => void;
  label: (path: string) => string;
  disabled?: boolean;
}

interface DiffFolderProps {
  folder: FileTreeFolder;
  depth: number;
  selected: string | null;
  overlapping: Set<string>;
  collapsed: Set<string>;
  onToggle: (path: string) => void;
  onSelect: (path: string) => void;
  onDiscard?: (path: string) => void;
  checks?: FileChecks;
  query?: string;
}

const rowClass = "flex min-h-8 w-full cursor-pointer items-center gap-2 rounded-[6px] py-1 pr-2 text-left hover:bg-raised hover:text-text";
const checkboxClass = "flex-none accent-[var(--accent)]";

const changeColor: Record<ChangedFile["changeKind"], string | undefined> = {
  Added: "text-good",
  Deleted: "text-warn",
  Modified: undefined
};

function indent(depth: number): { paddingLeft: string } {
  return { paddingLeft: `${8 + depth * 12}px` };
}

export function DiffFolder({ folder, depth, selected, overlapping, collapsed, onToggle, onSelect, onDiscard, checks, query = "" }: DiffFolderProps) {
  const row = (checkbox: ReactNode, content: ReactNode) =>
    checks ? (
      <div className="flex items-center gap-1.5" style={indent(depth)}>
        {checkbox}
        {content}
      </div>
    ) : (
      content
    );

  const fileRow = (file: ChangedFile) => {
    const overlaps = overlapping.has(file.path);
    return (
      <li key={file.path} className="group/file relative">
        {row(
          checks && (
            <input
              type="checkbox"
              aria-label={checks.label(file.path)}
              checked={checks.checked.has(file.path)}
              disabled={checks.disabled}
              onChange={(event) => checks.onCheck([file.path], event.target.checked)}
              className={checkboxClass}
            />
          ),
          <button
            type="button"
            className={cn(
              rowClass,
              checks && "pl-1",
              file.path === selected ? "bg-raised text-text" : "text-muted-foreground",
              onDiscard && file.uncommitted && "pr-8"
            )}
            style={checks ? undefined : indent(depth)}
            aria-current={file.path === selected ? "true" : undefined}
            aria-label={`${file.path}${file.uncommitted ? ", uncommitted" : ""}${overlaps ? ", overlaps with another lane" : ""}`}
            title={file.path}
            onClick={() => onSelect(file.path)}
          >
            <FileIcon path={file.path} />
            <span className={cn("min-w-0 flex-1 truncate font-mono text-xs", changeColor[file.changeKind], file.changeKind === "Deleted" && "line-through")}>
              <HighlightedText text={fileName(file.path)} query={query} />
            </span>
            {file.uncommitted && !checks && (
              <span className="size-1.5 flex-none rounded-full bg-[var(--accent)]" title="Uncommitted" data-testid="uncommitted-mark" />
            )}
            {overlaps && (
              <span className="flex-none text-warn" title="Overlaps with another lane">
                <TriangleAlert className="size-3.5" aria-hidden="true" />
                <span className="sr-only">, overlaps with another lane</span>
              </span>
            )}
            <i className={cn("flex-none font-mono text-xs not-italic", changeColor[file.changeKind] ?? "text-muted-foreground")}>{changeLetter(file)}</i>
          </button>
        )}
        {onDiscard && file.uncommitted && (
          <button
            type="button"
            className="absolute top-1/2 right-1 hidden size-6 -translate-y-1/2 cursor-pointer items-center justify-center rounded-sm text-muted-foreground group-hover/file:flex group-focus-within/file:flex hover:text-warn focus-visible:flex"
            aria-label={`Discard changes to ${file.path}`}
            title="Discard changes"
            onClick={() => onDiscard(file.path)}
          >
            <Undo2 className="size-3.5" aria-hidden="true" />
          </button>
        )}
      </li>
    );
  };

  return (
    <>
      {folder.folders.map((child) => {
        const open = !collapsed.has(child.path);
        return (
          <li key={child.path}>
            {row(
              checks && <FolderCheckbox folder={child} checks={checks} />,
              <button
                type="button"
                className={cn(rowClass, checks && "pl-1", "text-muted-foreground")}
                style={checks ? undefined : indent(depth)}
                aria-expanded={open}
                title={child.path}
                onClick={() => onToggle(child.path)}
              >
                <ChevronRight className={cn("size-3 flex-none transition-[rotate]", open && "rotate-90")} aria-hidden="true" />
                <FolderIcon open={open} />
                <span className="truncate font-mono text-xs">{child.name}</span>
              </button>
            )}
            {open && (
              <ul className="m-0 list-none p-0" role="group" aria-label={child.path}>
                <DiffFolder
                  folder={child}
                  depth={depth + 1}
                  selected={selected}
                  overlapping={overlapping}
                  collapsed={collapsed}
                  onToggle={onToggle}
                  onSelect={onSelect}
                  onDiscard={onDiscard}
                  checks={checks}
                  query={query}
                />
              </ul>
            )}
          </li>
        );
      })}
      {folder.files.map(fileRow)}
    </>
  );
}
