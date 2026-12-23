import type { ReactElement, ReactNode } from "react";
import { ChevronRight, Undo2 } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Checkbox } from "@/components/ui/checkbox";
import { Collapsible, CollapsibleContent, CollapsibleTrigger } from "@/components/ui/collapsible";
import { Hint } from "@/components/Hint";
import { t, type MessageKey } from "@/i18n";
import { cn } from "@/lib/utils";
import type { ChangedFile } from "../../api/types/radar";
import { FileIcon } from "../../components/FileIcon";
import { HighlightedText } from "./HighlightedText";
import { changeLetter } from "../../domain/radar/workspaceRadar";
import { ChangeCount } from "./ChangeCount";
import { fileName, type FileTreeFolder } from "./fileTree";
import type { OverlappingFiles } from "../../domain/radar/overlappingFiles";
import { FolderCheckbox } from "./FolderCheckbox";
import { StatusIcon } from "@/components/StatusIcon";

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
  overlapping: OverlappingFiles;
  collapsed: Set<string>;
  onToggle: (path: string) => void;
  onSelect: (path: string) => void;
  onDiscard?: (path: string) => void;
  checks?: FileChecks;
  query?: string;
}

const rowClass = "h-auto min-h-8 w-full min-w-0 shrink justify-start rounded-md py-1 pr-2 pl-0 text-left font-normal hover:bg-raised";

const changeColor: Record<ChangedFile["changeKind"], string | undefined> = {
  Added: "text-good",
  Deleted: "text-muted-foreground",
  Modified: undefined
};

function indent(depth: number): { paddingLeft: string } {
  return { paddingLeft: `${8 + depth * 12}px` };
}

const changeKindKeys: Record<ChangedFile["changeKind"], MessageKey> = {
  Added: "diff.file.kind.Added",
  Deleted: "diff.file.kind.Deleted",
  Modified: "diff.file.kind.Modified"
};

function splitFileName(name: string): { stem: string; extension: string } {
  const dot = name.lastIndexOf(".");
  if (dot <= 0) {
    return { stem: name, extension: "" };
  }

  return { stem: name.slice(0, dot), extension: name.slice(dot) };
}

function MiddleTruncatedName({ name, query, className }: { name: string; query: string; className: string }) {
  const { stem, extension } = splitFileName(name);
  return (
    <span data-file-name="" className={cn("flex", className)}>
      <span className="min-w-0 truncate">
        <HighlightedText text={stem} query={query} />
      </span>
      {extension && (
        <span className="flex-none">
          <HighlightedText text={extension} query={query} />
        </span>
      )}
    </span>
  );
}

function PathHint({ path, children }: { path: string; children: ReactElement }) {
  return (
    <Hint label={<span className="font-mono [overflow-wrap:anywhere]">{path}</span>} side="right">
      {children}
    </Hint>
  );
}

function changeHint(file: ChangedFile): string {
  const kind = t(changeKindKeys[file.changeKind]);
  return file.additions === undefined ? kind : t("diff.file.changeHint", { kind, additions: file.additions, deletions: file.deletions ?? 0 });
}

function fileLabel(file: ChangedFile, overlaps: boolean): string {
  return `${file.path}${file.uncommitted ? t("diff.file.uncommittedSuffix") : ""}${overlaps ? t("diff.file.overlapsSuffix") : ""}`;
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
    const otherLanes = overlapping.get(file.path);
    const overlaps = otherLanes !== undefined;
    const current = file.path === selected;
    return (
      <li key={file.path} data-flip-key={`file/${file.path}`} className="group/file relative">
        <div
          className={cn("flex items-center gap-1.5 rounded-md pr-2 transition-colors hover:bg-raised", current && "bg-raised")}
          style={indent(depth)}
        >
          {checks && (
            <Checkbox
              aria-label={checks.label(file.path)}
              checked={checks.checked.has(file.path)}
              disabled={checks.disabled}
              onCheckedChange={(checked) => checks.onCheck([file.path], checked === true)}
              className="flex-none"
            />
          )}
          <PathHint path={file.path}>
            <Button
              type="button"
              variant="ghost"
              className={cn(rowClass, "flex-1 pr-0 hover:bg-transparent hover:shadow-none", checks && "pl-1", current && "text-text")}
              aria-current={current ? "true" : undefined}
              aria-label={fileLabel(file, overlaps)}
              onClick={() => onSelect(file.path)}
            >
              <FileIcon path={file.path} />
              <MiddleTruncatedName
                name={fileName(file.path)}
                query={query}
                className={cn("min-w-0 flex-1 font-mono text-xs", changeColor[file.changeKind], file.changeKind === "Deleted" && "line-through")}
              />
              {file.uncommitted && !checks && (
                <Hint label={t("diff.file.uncommittedHint")}>
                  <span className="-m-1 flex-none p-1" data-testid="uncommitted-mark">
                    <span className="block size-1.5 rounded-full bg-text" />
                  </span>
                </Hint>
              )}
              {overlaps && (
                <Hint label={otherLanes.length > 0 ? t("diff.file.overlapsHint", { lanes: otherLanes.join(", ") }) : t("diff.file.overlaps")}>
                  <span className="flex-none" data-overlap-mark="">
                    <StatusIcon tone="warning" />
                  </span>
                </Hint>
              )}
            </Button>
          </PathHint>
          <Hint label={changeHint(file)}>
            <span aria-hidden="true" data-change-summary="" className="flex flex-none items-center gap-2">
              {file.additions !== undefined && (
                <span data-change-count="" className="@max-[960px]/diff:hidden">
                  <ChangeCount additions={file.additions} deletions={file.deletions ?? 0} />
                </span>
              )}
              <i className={cn("font-mono text-xs not-italic", changeColor[file.changeKind] ?? "text-muted-foreground")}>{changeLetter(file)}</i>
            </span>
          </Hint>
          {onDiscard && file.uncommitted && (
            <Hint label={t("diff.file.discard")}>
              <Button
                type="button"
                variant="ghost"
                size="icon-xs"
                className="absolute top-1/2 right-1 -translate-y-1/2 bg-raised opacity-0 group-hover/file:opacity-100 focus-visible:opacity-100"
                aria-label={t("diff.file.discardLabel", { path: file.path })}
                onClick={() => onDiscard(file.path)}
              >
                <Undo2 aria-hidden="true" />
              </Button>
            </Hint>
          )}
        </div>
      </li>
    );
  };

  return (
    <>
      {folder.folders.map((child) => {
        const open = !collapsed.has(child.path);
        return (
          <Collapsible key={child.path} asChild open={open} onOpenChange={() => onToggle(child.path)}>
            <li>
              <div data-flip-key={`folder/${child.path}`}>
                {row(
                  checks && <FolderCheckbox folder={child} checks={checks} />,
                  <PathHint path={child.path}>
                    <CollapsibleTrigger asChild>
                      <Button type="button" variant="ghost" className={cn(rowClass, checks && "pl-1")} style={checks ? undefined : indent(depth)}>
                        <ChevronRight className={cn("size-3 flex-none transition-[rotate] duration-base", open && "rotate-90")} aria-hidden="true" />
                        <FileIcon folder open={open} />
                        <span className="truncate font-mono text-xs">{child.name}</span>
                      </Button>
                    </CollapsibleTrigger>
                  </PathHint>
                )}
              </div>
              <CollapsibleContent asChild>
                <ul className="m-0 list-none p-0" aria-label={child.path}>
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
              </CollapsibleContent>
            </li>
          </Collapsible>
        );
      })}
      {folder.files.map(fileRow)}
    </>
  );
}
