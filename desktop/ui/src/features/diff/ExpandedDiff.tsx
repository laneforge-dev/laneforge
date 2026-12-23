import { Suspense, useMemo, useState, type KeyboardEvent, type ReactNode } from "react";
import { InlineCode } from "@/components/Code";
import { ChevronDown, ChevronLeft, ChevronRight, ChevronUp, Minimize2 } from "lucide-react";
import { isTauri } from "../../api/hostConnection";
import type { ChangedFile, DiffFileContent } from "../../api/types/radar";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogTitle } from "@/components/ui/dialog";
import { Hint } from "../../components/Hint";
import { KeyCombo } from "../../components/keyboard/KeyCombo";
import { LoadingOverlay } from "../../components/LoadingOverlay";
import { Segmented } from "../../components/Segmented";
import { commandKeys } from "../../components/keyboard/shortcutKeys";
import { useFullScreen } from "../../components/shell/useFullScreen";
import { t } from "@/i18n";
import { ariaKeyShortcuts, currentPlatform, type Platform } from "@/lib/keys";
import { cn } from "@/lib/utils";
import { DiffFileList } from "./DiffFileList";
import { ChangeCount } from "./ChangeCount";
import { ExpandedMonacoDiff } from "./diffEditors";
import { diffSide } from "./DiffEditorPane";
import { DiffFileBody } from "./DiffFileBody";
import { useExpandedDiffMode, type ExpandedDiffMode } from "./expandedDiffMode";
import { buildFileTree, fileName, folderPath, type FileTreeFolder } from "./fileTree";
import type { OverlappingFiles } from "../../domain/radar/overlappingFiles";

const textEntry = "input, textarea, select, [contenteditable]:not([contenteditable='false'])";
const dialogTrafficLightsInset = "pl-[70px]";

interface ExpandedDiffProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  title: string;
  subtitle: string | null;
  before: string;
  beforeLabel?: string;
  beforeHint?: string | null;
  after: string;
  files: ChangedFile[];
  selected: string | null;
  overlapping: OverlappingFiles;
  onSelect: (path: string) => void;
  file: DiffFileContent | null;
  error?: string | null;
  platform?: Platform;
  nativeWindow?: boolean;
}

interface ChangeState {
  path: string;
  count: number;
  active: number;
}

function treeOrder(folder: FileTreeFolder): ChangedFile[] {
  return [...folder.folders.flatMap(treeOrder), ...folder.files];
}

function isTyping(target: EventTarget | null): boolean {
  const element = target instanceof Element ? target : null;
  return element?.closest(textEntry) != null && element.closest(".monaco-editor") === null;
}

function NavButton({ label, keys, disabled, onClick, children }: { label: string; keys: string[]; disabled: boolean; onClick: () => void; children: ReactNode }) {
  return (
    <Hint label={label} keys={keys} side="bottom">
      <Button type="button" size="icon-xs" variant="ghost" aria-label={label} aria-keyshortcuts={ariaKeyShortcuts(keys)} disabled={disabled} onClick={onClick}>
        {children}
      </Button>
    </Hint>
  );
}

function ColumnHeaders({ mode, before, beforeLabel: beforeName, beforeHint, after, file }: { mode: ExpandedDiffMode; before: string; beforeLabel?: string; beforeHint?: string | null; after: string; file: DiffFileContent }) {
  const side = diffSide(file);
  if (side) {
    return (
      <div className="flex-none px-3 py-1.5 font-mono text-[11px] text-muted-foreground">
        <span className="block truncate" data-testid={side === "added" ? "expanded-diff-before" : "expanded-diff-after"}>
          {side === "added" ? t("diff.expanded.added", { base: before }) : t("diff.expanded.deleted", { branch: after })}
        </span>
      </div>
    );
  }

  const beforeLabel = beforeName ?? t("diff.expanded.before", { base: before });
  const afterLabel = t("diff.expanded.after", { branch: after });
  const beforeTag = (
    <span className="truncate" data-testid="expanded-diff-before" title={beforeHint ?? undefined}>
      {beforeLabel}
    </span>
  );
  return (
    <div className={cn("grid flex-none font-mono text-[11px] text-muted-foreground", mode === "split" && "grid-cols-2")}>
      {mode === "split" ? (
        <>
          <span className="flex min-w-0 px-3 py-1.5">{beforeTag}</span>
          <span className="truncate px-3 py-1.5" data-testid="expanded-diff-after">{afterLabel}</span>
        </>
      ) : (
        <span className="flex min-w-0 items-center gap-2 px-3 py-1.5">
          {beforeTag}
          <span aria-hidden="true">→</span>
          <span className="truncate" data-testid="expanded-diff-after">{afterLabel}</span>
        </span>
      )}
    </div>
  );
}

export function ExpandedDiff({ open, onOpenChange, title, subtitle, before, beforeLabel, beforeHint = null, after, files, selected, overlapping, onSelect, file, error = null, platform = currentPlatform(), nativeWindow = isTauri() }: ExpandedDiffProps) {
  const macWindow = nativeWindow && platform === "mac";
  const fullScreen = useFullScreen(macWindow);
  const [mode, setMode] = useExpandedDiffMode();
  const [changes, setChanges] = useState<ChangeState | null>(null);
  const ordered = useMemo(() => treeOrder(buildFileTree(files)), [files]);
  const fileIndex = ordered.findIndex((candidate) => candidate.path === selected);
  const selectedFile = fileIndex >= 0 ? ordered[fileIndex] : undefined;
  const current = changes && changes.path === selected ? changes : null;
  const activeChange = current && current.count > 0 ? current.active : null;
  const toggleKeys = commandKeys("expand-diff")?.keys ?? [];

  const moveFile = (step: number) => {
    if (ordered.length < 2) {
      return;
    }

    const next = ordered[(Math.max(fileIndex, 0) + step + ordered.length) % ordered.length];
    if (next) {
      onSelect(next.path);
    }
  };

  const moveChange = (step: number) => {
    if (!current || current.count === 0) {
      return;
    }

    const active = Math.min(current.count - 1, Math.max(0, current.active + step));
    setChanges({ ...current, active });
  };

  const onChanges = (count: number) => {
    if (!selected) {
      return;
    }

    setChanges((previous) =>
      previous && previous.path === selected
        ? { ...previous, count, active: Math.min(previous.active, Math.max(0, count - 1)) }
        : { path: selected, count, active: 0 }
    );
  };

  const onKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
    if (event.defaultPrevented || event.nativeEvent.isComposing) {
      return;
    }

    const mod = event.metaKey || event.ctrlKey;
    if (mod && event.shiftKey && !event.altKey && event.key === "Enter") {
      event.preventDefault();
      onOpenChange(false);
      return;
    }

    if (mod || event.altKey || event.shiftKey || event.repeat || isTyping(event.target)) {
      return;
    }

    const actions: Record<string, () => void> = {
      j: () => moveFile(1),
      k: () => moveFile(-1),
      n: () => moveChange(1),
      p: () => moveChange(-1)
    };
    const action = actions[event.key.toLowerCase()];
    if (action) {
      event.preventDefault();
      action();
    }
  };

  const counter = t("diff.expanded.changeCounter", { current: activeChange === null ? 0 : activeChange + 1, total: current?.count ?? 0 });

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent
        showCloseButton={false}
        data-testid="expanded-diff"
        onKeyDown={onKeyDown}
        onEscapeKeyDown={(event) => {
          if (isTyping(event.target) || (event.target instanceof Element && event.target.closest(".find-widget"))) {
            event.preventDefault();
          }
        }}
        className="top-2 left-2 flex h-[calc(100vh-16px)] max-h-none w-[calc(100vw-16px)] max-w-none translate-x-0 translate-y-0 flex-col gap-0 overflow-hidden rounded-lg p-0 sm:max-w-none"
      >
        <div data-slot="expanded-diff-header" className={cn("flex min-w-0 flex-none items-center gap-2 border-b border-divider px-3 py-2", macWindow && !fullScreen && dialogTrafficLightsInset)}>
          <Hint label={t("diff.expanded.collapse")} keys={["Esc"]} side="bottom">
            <Button type="button" size="icon-xs" variant="ghost" aria-label={t("diff.expanded.collapse")} onClick={() => onOpenChange(false)}>
              <Minimize2 aria-hidden="true" />
            </Button>
          </Hint>
          <span aria-hidden="true" className="h-4 w-px bg-divider" />
          <div className="flex min-w-0 flex-1 items-baseline gap-2">
            <DialogTitle className="min-w-0 truncate text-[13px] font-semibold" title={title}>
              {title}
            </DialogTitle>
            {subtitle && <span className="min-w-0 truncate text-xs text-muted-foreground" title={subtitle}>{subtitle}</span>}
            <DialogDescription className="sr-only">{t("diff.expanded.description")}</DialogDescription>
          </div>
          <Segmented
            label={t("diff.expanded.layout")}
            value={mode}
            onChange={setMode}
            compact
            options={[
              { value: "unified", label: t("diff.expanded.unified") },
              { value: "split", label: t("diff.expanded.sideBySide") }
            ]}
          />
          <span aria-hidden="true" className="h-4 w-px bg-divider" />
          <div className="flex items-center gap-0.5">
            <NavButton label={t("diff.expanded.previousChange")} keys={["P"]} disabled={activeChange === null || activeChange <= 0} onClick={() => moveChange(-1)}>
              <ChevronUp aria-hidden="true" />
            </NavButton>
            <span
              className="min-w-12 text-center text-xs text-muted-foreground tabular-nums"
              data-testid="expanded-diff-change-counter"
            >
              {counter}
            </span>
            <NavButton
              label={t("diff.expanded.nextChange")}
              keys={["N"]}
              disabled={activeChange === null || current === null || activeChange >= current.count - 1}
              onClick={() => moveChange(1)}
            >
              <ChevronDown aria-hidden="true" />
            </NavButton>
          </div>
          <span aria-hidden="true" className="h-4 w-px bg-divider" />
          <div className="flex items-center gap-0.5">
            <NavButton label={t("diff.expanded.previousFile")} keys={["K"]} disabled={ordered.length < 2} onClick={() => moveFile(-1)}>
              <ChevronLeft aria-hidden="true" />
            </NavButton>
            <span className="min-w-12 text-center text-xs text-muted-foreground tabular-nums" data-testid="expanded-diff-file-counter">
              {t("diff.expanded.changeCounter", { current: fileIndex + 1, total: ordered.length })}
            </span>
            <NavButton label={t("diff.expanded.nextFile")} keys={["J"]} disabled={ordered.length < 2} onClick={() => moveFile(1)}>
              <ChevronRight aria-hidden="true" />
            </NavButton>
          </div>
        </div>
        <div className="grid min-h-0 flex-1 grid-cols-[280px_minmax(0,1fr)] max-[1000px]:grid-cols-[220px_minmax(0,1fr)]">
          <aside className="m-2 mr-0 flex min-h-0 flex-col overflow-hidden rounded-lg bg-raised/60 p-3">
            <DiffFileList files={files} selected={selected} overlapping={overlapping} onSelect={onSelect} />
          </aside>
          <section className="flex min-h-0 min-w-0 flex-col bg-bg">
            {selected && (
              <div className="flex min-w-0 flex-none items-baseline gap-2 px-4 pt-3 pb-1">
                <InlineCode className="bg-transparent px-0 text-[13px]" title={selected}>{fileName(selected)}</InlineCode>
                {selectedFile?.additions !== undefined && <ChangeCount additions={selectedFile.additions} deletions={selectedFile.deletions ?? 0} />}
                {folderPath(selected) && <small className="min-w-0 truncate text-xs text-muted-foreground">{folderPath(selected)}</small>}
              </div>
            )}
            <div className="relative flex min-h-0 flex-1 flex-col">
              <DiffFileBody file={file} selected={selected} error={error}>
                {(shown) => (
                  <>
                    <ColumnHeaders mode={mode} before={before} beforeLabel={beforeLabel} beforeHint={beforeHint} after={after} file={shown} />
                    <div className="relative min-h-0 flex-1">
                      <Suspense fallback={<LoadingOverlay label={t("diff.openingEditor")} />}>
                        <ExpandedMonacoDiff
                          path={shown.path}
                          original={shown.original ?? ""}
                          modified={shown.modified ?? ""}
                          sideBySide={mode === "split"}
                          side={diffSide(shown)}
                          activeChange={activeChange}
                          onChanges={onChanges}
                        />
                      </Suspense>
                    </div>
                  </>
                )}
              </DiffFileBody>
            </div>
          </section>
        </div>
        <div className="flex flex-none items-center gap-4 px-4 py-1.5 text-[11px] text-muted-foreground">
          <span className="flex items-center gap-1.5">
            <KeyCombo keys={["J", "K"]} />
            {t("diff.expanded.files")}
          </span>
          <span className="flex items-center gap-1.5">
            <KeyCombo keys={["N", "P"]} />
            {t("diff.expanded.changes")}
          </span>
          <span className="ml-auto flex items-center gap-1.5">
            <KeyCombo keys={toggleKeys} />
            <span>{t("shortcuts.or")}</span>
            <KeyCombo keys={["Esc"]} />
            {t("diff.expanded.close")}
          </span>
        </div>
      </DialogContent>
    </Dialog>
  );
}
