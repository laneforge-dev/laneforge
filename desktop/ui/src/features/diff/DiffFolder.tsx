import type { ChangedFile } from "../../api/types/radar";
import { FileIcon } from "../../components/FileIcon";
import { HighlightedText } from "../../components/HighlightedText";
import { FolderIcon } from "../../components/FolderIcon";
import { ChevronRight } from "lucide-react";
import { cn } from "@/lib/utils";
import { changeLetter } from "../radar/workspaceRadar";
import { fileName, type FileTreeFolder } from "./fileTree";

interface DiffFolderProps {
  folder: FileTreeFolder;
  depth: number;
  selected: string | null;
  overlapping: Set<string>;
  collapsed: Set<string>;
  onToggle: (path: string) => void;
  onSelect: (path: string) => void;
  query?: string;
}

const rowClass = "flex min-h-8 w-full cursor-pointer items-center gap-2 rounded-[6px] py-1 pr-2 text-left hover:bg-raised hover:text-text";

function indent(depth: number): { paddingLeft: string } {
  return { paddingLeft: `${8 + depth * 12}px` };
}

export function DiffFolder({ folder, depth, selected, overlapping, collapsed, onToggle, onSelect, query = "" }: DiffFolderProps) {
  const fileRow = (file: ChangedFile) => {
    const overlaps = overlapping.has(file.path);
    return (
      <li key={file.path}>
        <button
          type="button"
          className={cn(rowClass, file.path === selected ? "bg-raised text-text" : "text-muted-foreground")}
          style={indent(depth)}
          aria-current={file.path === selected ? "true" : undefined}
          aria-label={`${file.path}${overlaps ? ", overlaps with another lane" : ""}`}
          title={file.path}
          onClick={() => onSelect(file.path)}
        >
          <FileIcon path={file.path} />
          <span className="min-w-0 flex-1 truncate font-mono text-xs">
            <HighlightedText text={fileName(file.path)} query={query} />
          </span>
          <i className={cn("flex-none font-mono text-xs not-italic", overlaps ? "text-warn" : file.changeKind === "Added" ? "text-good" : "text-muted-foreground")}>{changeLetter(file)}</i>
          {overlaps && <span className="sr-only">, overlaps with another lane</span>}
        </button>
      </li>
    );
  };

  return (
    <>
      {folder.folders.map((child) => {
        const open = !collapsed.has(child.path);
        return (
          <li key={child.path}>
            <button
              type="button"
              className={cn(rowClass, "text-muted-foreground")}
              style={indent(depth)}
              aria-expanded={open}
              title={child.path}
              onClick={() => onToggle(child.path)}
            >
              <ChevronRight className={cn("size-3 flex-none transition-[rotate]", open && "rotate-90")} aria-hidden="true" />
              <FolderIcon open={open} />
              <span className="truncate font-mono text-xs">{child.name}</span>
            </button>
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
