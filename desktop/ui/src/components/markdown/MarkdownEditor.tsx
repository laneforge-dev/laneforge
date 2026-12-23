import { useLayoutEffect, useRef, useState, type ClipboardEvent, type DragEvent, type KeyboardEvent, type ReactNode } from "react";
import { Bold, Code, Heading2, Italic, Link2, List, ListChecks, ListOrdered, Maximize2, Minimize2, Paperclip, Quote, Redo2, Undo2, Upload } from "lucide-react";
import { toast } from "sonner";
import { Segmented } from "@/components/Segmented";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Kbd } from "@/components/ui/kbd";
import { Textarea } from "@/components/ui/textarea";
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip";
import { t, type MessageKey } from "@/i18n";
import { keyLabel, type KeyCombo } from "@/lib/keys";
import { cn } from "@/lib/utils";
import { attachmentMarkdown, type TaskAttachmentRef } from "../../domain/tasks/taskAttachments";
import { taskProblem } from "../../domain/tasks/taskStore";
import { MarkdownView } from "./MarkdownView";
import { applyMarkdownAction, continueList, indentLines, insertAt, isListLine, wordCount, type MarkdownAction, type TextSelection } from "./markdownEditing";

interface ToolDefinition {
  action: MarkdownAction;
  label: MessageKey;
  icon: ReactNode;
  keys: KeyCombo;
}

const tools: ToolDefinition[] = [
  { action: "heading", label: "tasks.markdown.heading", icon: <Heading2 />, keys: { key: "2", mod: true, shift: true } },
  { action: "bold", label: "tasks.markdown.bold", icon: <Bold />, keys: { key: "B", mod: true } },
  { action: "italic", label: "tasks.markdown.italic", icon: <Italic />, keys: { key: "I", mod: true } },
  { action: "code", label: "tasks.markdown.code", icon: <Code />, keys: { key: "E", mod: true } },
  { action: "link", label: "tasks.markdown.link", icon: <Link2 />, keys: { key: "K", mod: true } },
  { action: "list", label: "tasks.markdown.list", icon: <List />, keys: { key: "8", mod: true, shift: true } },
  { action: "ordered", label: "tasks.markdown.ordered", icon: <ListOrdered />, keys: { key: "7", mod: true, shift: true } },
  { action: "task", label: "tasks.markdown.checklist", icon: <ListChecks />, keys: { key: "9", mod: true, shift: true } },
  { action: "quote", label: "tasks.markdown.quote", icon: <Quote />, keys: { key: ".", mod: true, shift: true } }
];

const undoKeys: KeyCombo = { key: "Z", mod: true };
const redoKeys: KeyCombo = { key: "Z", mod: true, shift: true };
const fullScreenKeys: KeyCombo = { key: "F", mod: true, shift: true };
const submitKeys: KeyCombo = { key: "↵", mod: true };

const shortcuts: Record<string, MarkdownAction> = { b: "bold", i: "italic", e: "code", k: "link" };
const shiftShortcuts: Record<string, MarkdownAction> = { Digit2: "heading", Digit7: "ordered", Digit8: "list", Digit9: "task", Period: "quote" };

interface HistoryEntry {
  text: string;
  selection: TextSelection;
}

type Layout = "write" | "split" | "preview";

interface MarkdownEditorProps {
  label: string;
  value: string;
  onChange: (value: string) => void;
  placeholder?: string;
  minHeight?: number;
  autoFocus?: boolean;
  onSubmit?: () => void;
  onEscape?: () => void;
  onFiles?: (files: File[]) => Promise<TaskAttachmentRef[]>;
  onAttachFiles?: (files: File[]) => void;
  attachments?: ReactNode;
  frame?: "strong" | "subtle";
  invalid?: boolean;
  inputId?: string;
  taskId?: string;
  className?: string;
}

function hasFiles(event: DragEvent): boolean {
  return Array.from(event.dataTransfer?.types ?? []).includes("Files");
}

function ToolButton({ label, keys, onClick, disabled, children }: { label: string; keys?: KeyCombo; onClick: () => void; disabled?: boolean; children: ReactNode }) {
  return (
    <Tooltip>
      <TooltipTrigger asChild>
        <Button type="button" size="icon-xs" variant="ghost" aria-label={label} disabled={disabled} onMouseDown={(event) => event.preventDefault()} onClick={onClick}>
          {children}
        </Button>
      </TooltipTrigger>
      <TooltipContent>
        {label}
        {keys && <Kbd className="ml-1.5">{keyLabel(keys)}</Kbd>}
      </TooltipContent>
    </Tooltip>
  );
}

function DropOverlay() {
  return (
    <div className="pointer-events-none absolute inset-0 z-10 grid place-items-center rounded-[inherit] bg-bg/90">
      <span className="grid justify-items-center gap-1 text-center">
        <Upload className="size-5 text-muted-foreground" aria-hidden="true" />
        <strong className="text-[13px] font-semibold">{t("tasks.markdown.dropTitle")}</strong>
        <span className="text-[11.5px] text-muted-foreground">{t("tasks.markdown.dropHint")}</span>
      </span>
    </div>
  );
}

export function MarkdownEditor({
  label,
  value,
  onChange,
  placeholder,
  minHeight = 140,
  autoFocus,
  onSubmit,
  onEscape,
  onFiles,
  onAttachFiles,
  attachments: attached,
  frame = "strong",
  invalid,
  inputId,
  taskId,
  className
}: MarkdownEditorProps) {
  const [mode, setMode] = useState<"write" | "preview">("write");
  const [expanded, setExpanded] = useState(false);
  const [layout, setLayout] = useState<Layout>("split");
  const [dragging, setDragging] = useState(false);
  const [uploading, setUploading] = useState(false);
  const area = useRef<HTMLTextAreaElement | null>(null);
  const latest = useRef(value);
  latest.current = value;
  const picker = useRef<HTMLInputElement>(null);
  const pendingSelection = useRef<TextSelection | null>(autoFocus ? { start: value.length, end: value.length } : null);
  const dragDepth = useRef(0);

  const history = useRef<{ entries: HistoryEntry[]; index: number }>({ entries: [{ text: value, selection: { start: value.length, end: value.length } }], index: 0 });
  const [, setHistoryVersion] = useState(0);
  const canUndo = history.current.index > 0;
  const canRedo = history.current.index < history.current.entries.length - 1;

  useLayoutEffect(() => {
    const element = area.current;
    if (element && pendingSelection.current) {
      element.focus();
      element.setSelectionRange(pendingSelection.current.start, pendingSelection.current.end);
      pendingSelection.current = null;
    }
  });

  const record = (text: string, selection: TextSelection) => {
    const state = history.current;
    const entries = [...state.entries.slice(0, state.index + 1), { text, selection }].slice(-200);
    history.current = { entries, index: entries.length - 1 };
    setHistoryVersion((version) => version + 1);
  };

  const update = (text: string, selection?: TextSelection) => {
    latest.current = text;
    onChange(text);
    const element = area.current;
    record(text, selection ?? { start: element?.selectionStart ?? text.length, end: element?.selectionEnd ?? text.length });
    if (selection) {
      pendingSelection.current = selection;
    }
  };

  const travel = (step: number) => {
    const state = history.current;
    const index = state.index + step;
    const target = state.entries[index];
    if (!target) {
      return;
    }

    history.current = { ...state, index };
    onChange(target.text);
    pendingSelection.current = target.selection;
    setHistoryVersion((version) => version + 1);
  };

  const selection = (): TextSelection => ({ start: area.current?.selectionStart ?? value.length, end: area.current?.selectionEnd ?? value.length });

  const run = (action: MarkdownAction) => {
    const result = applyMarkdownAction(action, value, selection());
    update(result.text, result.selection);
  };

  const acceptsFiles = onFiles !== undefined || onAttachFiles !== undefined;

  const attach = async (files: File[]) => {
    if (files.length === 0) {
      return;
    }

    if (onAttachFiles) {
      onAttachFiles(files);
      return;
    }

    if (!onFiles) {
      return;
    }

    const caret = selection().end;
    setUploading(true);
    try {
      const attachments = await onFiles(files);
      if (attachments.length > 0) {
        const current = latest.current;
        const result = insertAt(current, Math.min(caret, current.length), attachments.map(attachmentMarkdown).join("\n"));
        update(result.text, result.selection);
      }
    } catch (error) {
      toast.error(t("tasks.markdown.attachFailed"), { description: taskProblem(error, t("tasks.toast.unknown")) });
    } finally {
      setUploading(false);
    }
  };

  const dropHandlers = acceptsFiles
    ? {
        onDragEnter: (event: DragEvent) => {
          if (!hasFiles(event)) {
            return;
          }
          event.preventDefault();
          dragDepth.current += 1;
          setDragging(true);
        },
        onDragOver: (event: DragEvent) => {
          if (hasFiles(event)) {
            event.preventDefault();
          }
        },
        onDragLeave: () => {
          dragDepth.current = Math.max(0, dragDepth.current - 1);
          if (dragDepth.current === 0) {
            setDragging(false);
          }
        },
        onDrop: (event: DragEvent) => {
          if (!hasFiles(event)) {
            return;
          }
          event.preventDefault();
          event.stopPropagation();
          dragDepth.current = 0;
          setDragging(false);
          void attach(Array.from(event.dataTransfer.files));
        }
      }
    : {};

  const onPaste = (event: ClipboardEvent<HTMLTextAreaElement>) => {
    const files = Array.from(event.clipboardData?.files ?? []);
    if (files.length > 0 && acceptsFiles) {
      event.preventDefault();
      void attach(files);
    }
  };

  const onKeyDown = (event: KeyboardEvent<HTMLTextAreaElement>) => {
    const element = event.currentTarget;
    const mod = event.metaKey || event.ctrlKey;
    const key = event.key.toLowerCase();
    if (mod && key === "z") {
      event.preventDefault();
      travel(event.shiftKey ? 1 : -1);
      return;
    }

    if (mod && event.shiftKey && key === "f") {
      event.preventDefault();
      setExpanded((current) => !current);
      return;
    }

    if (mod && event.shiftKey && shiftShortcuts[event.code]) {
      event.preventDefault();
      run(shiftShortcuts[event.code]);
      return;
    }

    if (mod && event.key === "Enter") {
      event.preventDefault();
      onSubmit?.();
      return;
    }

    if (mod && !event.shiftKey && shortcuts[key]) {
      event.preventDefault();
      run(shortcuts[key]);
      return;
    }

    if (event.key === "Tab" && !mod && !event.altKey) {
      const multiline = value.slice(element.selectionStart, element.selectionEnd).includes("\n");
      if (multiline || isListLine(value, element.selectionStart)) {
        event.preventDefault();
        const result = indentLines(value, selection(), event.shiftKey);
        update(result.text, result.selection);
      }
      return;
    }

    if (event.key === "Enter" && !event.shiftKey && !event.nativeEvent.isComposing && element.selectionStart === element.selectionEnd) {
      const continued = continueList(value, element.selectionStart);
      if (continued) {
        event.preventDefault();
        update(continued.text, continued.selection);
      }
    }
  };

  const toolbar = (
    <div className="flex min-w-0 flex-wrap items-center text-muted-foreground">
      {tools.map((tool) => (
        <ToolButton key={tool.action} label={t(tool.label)} keys={tool.keys} onClick={() => run(tool.action)}>
          {tool.icon}
        </ToolButton>
      ))}
      {acceptsFiles && (
        <ToolButton label={t("tasks.markdown.attach")} onClick={() => picker.current?.click()} disabled={uploading}>
          <Paperclip />
        </ToolButton>
      )}
      <span aria-hidden="true" className="mx-1 h-4 w-px bg-divider" />
      <ToolButton label={t("tasks.markdown.undo")} keys={undoKeys} onClick={() => travel(-1)} disabled={!canUndo}>
        <Undo2 />
      </ToolButton>
      <ToolButton label={t("tasks.markdown.redo")} keys={redoKeys} onClick={() => travel(1)} disabled={!canRedo}>
        <Redo2 />
      </ToolButton>
    </div>
  );

  useLayoutEffect(() => {
    const field = area.current;
    if (!expanded || !field) {
      return;
    }
    field.style.height = "auto";
    field.style.height = `${field.scrollHeight}px`;
  }, [expanded, layout, value]);

  const textareaProps = {
    "aria-label": label,
    "aria-invalid": invalid || undefined,
    value,
    placeholder,
    onChange: (event: { target: HTMLTextAreaElement }) => update(event.target.value),
    onKeyDown,
    onPaste
  };

  const writing = mode === "write";

  const escapeCompact = (event: KeyboardEvent<HTMLDivElement>) => {
    if (event.key !== "Escape" || !onEscape || expanded || event.defaultPrevented || event.nativeEvent.isComposing) {
      return;
    }

    event.preventDefault();
    event.stopPropagation();
    onEscape();
  };

  return (
    <div
      data-slot="markdown-editor"
      className={cn("focus-border-within relative grid min-w-0 rounded-md border bg-raised/60", frame === "subtle" ? "border-transparent" : "border-divider", invalid && "border-destructive", className)}
      {...dropHandlers}
      onKeyDown={escapeCompact}
    >
      {dragging && !expanded && <DropOverlay />}
      <Input
        ref={picker}
        type="file"
        multiple
        hidden
        aria-hidden="true"
        tabIndex={-1}
        data-testid="markdown-file-input"
        onChange={(event) => {
          const files = Array.from(event.target.files ?? []);
          event.target.value = "";
          void attach(files);
        }}
      />
      <div className="flex min-w-0 items-center gap-1 px-1.5 py-1">
        <Segmented
          label={t("tasks.markdown.mode", { label })}
          value={mode}
          onChange={setMode}
          options={[
            { value: "write", label: t("tasks.markdown.write") },
            { value: "preview", label: t("tasks.markdown.preview") }
          ]}
        />
        {writing && toolbar}
        <span className="ml-auto text-muted-foreground">
          <ToolButton label={t("tasks.markdown.fullScreen")} keys={fullScreenKeys} onClick={() => setExpanded(true)}>
            <Maximize2 />
          </ToolButton>
        </span>
      </div>
      {writing ? (
        <Textarea
          {...textareaProps}
          ref={expanded ? undefined : area}
          id={inputId}
          autoFocus={autoFocus}
          className="rounded-none border-0 bg-transparent text-[13.5px] leading-relaxed focus-visible:shadow-none"
          style={{ minHeight }}
        />
      ) : (
        <div className="overflow-auto px-3 py-2 text-[13.5px]" style={{ minHeight }}>
          <MarkdownView text={value} taskId={taskId} />
        </div>
      )}
      {attached}
      <div className="flex min-w-0 items-center gap-2 px-3 pb-1.5 text-[11px] text-muted-foreground">
        <Badge variant="secondary" className="font-mono font-normal">{t("tasks.markdown.badge")}</Badge>
        {uploading ? <span role="status">{t("tasks.markdown.uploading")}</span> : <span>{t("tasks.markdown.hint", { submit: keyLabel(submitKeys) })}</span>}
      </div>
      <Dialog open={expanded} onOpenChange={setExpanded}>
        <DialogContent
          showCloseButton={false}
          aria-describedby={undefined}
          onEscapeKeyDown={(event) => {
            if (onEscape) {
              event.preventDefault();
              onEscape();
            }
          }}
          className="top-2 left-2 flex h-[calc(100vh-16px)] max-h-none w-[calc(100vw-16px)] max-w-none translate-x-0 translate-y-0 flex-col gap-0 overflow-hidden rounded-lg p-0 sm:max-w-none"
        >
          <div className="flex min-w-0 items-center gap-2 border-b border-divider px-4 py-2">
            <DialogTitle className="text-[13px] font-semibold">{label}</DialogTitle>
            <span aria-hidden="true" className="mx-2 h-4 w-px bg-divider" />
            {toolbar}
            <Segmented
              label={t("tasks.markdown.layout")}
              value={layout}
              onChange={setLayout}
              className="ml-auto"
              options={[
                { value: "write", label: t("tasks.markdown.write") },
                { value: "split", label: t("tasks.markdown.split") },
                { value: "preview", label: t("tasks.markdown.preview") }
              ]}
            />
            <ToolButton label={t("tasks.markdown.exitFullScreen")} keys={onEscape ? fullScreenKeys : { key: "Esc" }} onClick={() => setExpanded(false)}>
              <Minimize2 />
            </ToolButton>
          </div>
          <div className="relative min-h-0 flex-1 overflow-y-auto" {...dropHandlers}>
            {dragging && <DropOverlay />}
            <div className={cn("grid min-h-full items-stretch", layout === "split" && "grid-cols-2")}>
              {layout !== "preview" && (
                <Textarea
                  {...textareaProps}
                  ref={expanded ? area : undefined}
                  className="!max-h-none min-h-full resize-none overflow-hidden rounded-none border-0 border-r border-divider bg-transparent px-8 py-6 font-mono text-[13px] leading-relaxed"
                />
              )}
              {layout !== "write" && (
                <div className={cn("px-8 py-6", layout === "split" ? "text-[13px] leading-relaxed" : "text-[14px]")}>
                  <div className={cn(layout !== "split" && "mx-auto max-w-[720px]")}>
                    <MarkdownView text={value} taskId={taskId} mirror={layout === "split"} />
                  </div>
                </div>
              )}
            </div>
          </div>
          <div className="flex items-center gap-3 px-4 py-1.5 text-[11px] text-muted-foreground">
            <span>{t("tasks.markdown.words", { count: wordCount(value) })}</span>
            <span className="ml-auto">{onEscape ? t("tasks.markdown.fullScreenCloseHint", { fullScreen: keyLabel(fullScreenKeys) }) : t("tasks.markdown.fullScreenHint")}</span>
          </div>
        </DialogContent>
      </Dialog>
    </div>
  );
}
