import { useEffect, useMemo, useRef, useState, type FormEvent, type KeyboardEvent } from "react";
import { useSearchShortcut } from "@/components/keyboard/useSearchShortcut";
import { useFlipList } from "@/lib/motion";
import { Check, ChevronDown, Pencil, Plus } from "lucide-react";
import { Chip } from "@/components/Chip";
import { SwatchGroup } from "@/components/SwatchGroup";
import { ConfirmDialog } from "@/components/ConfirmDialog";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Popover, PopoverContent, PopoverTitle, PopoverTrigger } from "@/components/ui/popover";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import { ApiError } from "../../api/apiError";
import type { Repository } from "../../api/types/repositories";
import type { TaskLabel } from "../../api/types/tasks";
import { labelColors } from "../../domain/tasks/taskLabels";
import { createLabel, deleteLabel, labelsStore, loadLabels, taskProblem, tasksStore, updateLabel } from "../../domain/tasks/taskStore";
import { useStore } from "../../state/createStore";
import { reportFailure } from "./TaskMenus";
import { LabelDot } from "./taskParts";

interface LabelPickerProps {
  repository: Pick<Repository, "id" | "name">;
  value: string[];
  onChange: (names: string[]) => void;
  known?: Pick<TaskLabel, "name" | "color">[];
  showNames?: boolean;
  size?: "xs" | "sm";
  align?: "start" | "center" | "end";
  variant?: "ghost" | "outline";
  side?: "top" | "bottom";
  className?: string;
}

const fallbackColor = "var(--muted-foreground)";
const maximumNameLength = 64;

function problemText(problem: unknown, fallback: string): string {
  if (problem instanceof ApiError) {
    return problem.fieldError("name") ?? taskProblem(problem, fallback);
  }

  return taskProblem(problem, fallback);
}

function sameColor(left: string, right: string): boolean {
  return left.toLowerCase() === right.toLowerCase();
}

function useLabelUsage(repositoryId: string): (labelId: string) => number | null {
  const { byId, loaded } = useStore(tasksStore);
  const counts = useMemo(() => {
    const result = new Map<string, number>();
    for (const task of Object.values(byId)) {
      if (task.repositoryId !== repositoryId) {
        continue;
      }
      for (const label of task.labels) {
        result.set(label.id, (result.get(label.id) ?? 0) + 1);
      }
    }
    return result;
  }, [byId, repositoryId]);

  return (labelId) => (loaded ? (counts.get(labelId) ?? 0) : null);
}

interface CheckMarkProps {
  checked: boolean;
}

function CheckMark({ checked }: CheckMarkProps) {
  return (
    <span aria-hidden="true" className={cn("grid size-3.5 flex-none place-items-center rounded-[3px] border", checked ? "border-text bg-text text-surface" : "border-line-strong bg-surface")}>
      {checked && <Check className="size-2.5" strokeWidth={3.5} />}
    </span>
  );
}

interface LabelRowProps {
  label: TaskLabel;
  checked: boolean;
  onToggle: () => void;
  onEdit: () => void;
  onMove: (step: 1 | -1) => void;
}

function LabelRow({ label, checked, onToggle, onEdit, onMove }: LabelRowProps) {
  const onKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
    if (event.key === "ArrowDown" || event.key === "ArrowUp") {
      event.preventDefault();
      onMove(event.key === "ArrowDown" ? 1 : -1);
      return;
    }

    if (event.key === " " || event.key === "Enter") {
      event.preventDefault();
      onToggle();
      return;
    }

    if (event.key === "ArrowRight" || event.key === "e" || event.key === "E") {
      event.preventDefault();
      onEdit();
    }
  };

  return (
    <div data-flip-key={label.id} className="group/row flex min-h-8 items-center gap-1 rounded-md pr-1 transition-colors duration-fast hover:bg-raised has-[:focus-visible]:bg-raised">
      <div
        role="checkbox"
        aria-checked={checked}
        aria-label={label.name}
        tabIndex={-1}
        data-label-row=""
        className="flex min-w-0 flex-1 cursor-pointer items-center gap-2 self-stretch rounded-md px-2 outline-none"
        onClick={onToggle}
        onKeyDown={onKeyDown}
      >
        <CheckMark checked={checked} />
        <LabelDot color={label.color} />
        <span className="truncate">{label.name}</span>
      </div>
      <Button
        size="icon-xs"
        variant="ghost"
        tabIndex={-1}
        aria-label={t("tasks.labels.edit", { name: label.name })}
        onClick={onEdit}
      >
        <Pencil />
      </Button>
    </div>
  );
}

interface EditLabelViewProps {
  label: TaskLabel;
  titleId: string;
  usage: number | null;
  onBack: () => void;
  onSaved: (before: TaskLabel, after: TaskLabel) => void;
  onDelete: () => void;
  onBusyChange: (busy: boolean) => void;
  repositoryId: string;
}

function EditLabelView({ label, titleId, usage, onBack, onSaved, onDelete, onBusyChange, repositoryId }: EditLabelViewProps) {
  const [name, setName] = useState(label.name);
  const [color, setColor] = useState(label.color);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const hintId = `${titleId}-edit-hint`;
  const trimmed = name.trim();
  const changed = trimmed !== label.name || !sameColor(color, label.color);

  const save = async (event: FormEvent) => {
    event.preventDefault();
    event.stopPropagation();
    if (busy) {
      return;
    }

    if (!trimmed) {
      setError(t("tasks.labels.nameRequired"));
      return;
    }

    if (!changed) {
      onBack();
      return;
    }

    setBusy(true);
    onBusyChange(true);
    setError(null);
    try {
      const saved = await updateLabel(repositoryId, label.id, {
        ...(trimmed !== label.name && { name: trimmed }),
        ...(!sameColor(color, label.color) && { color })
      });
      onSaved(label, saved);
    } catch (problem) {
      setError(problemText(problem, t("tasks.labels.saveFailed")));
    } finally {
      setBusy(false);
      onBusyChange(false);
    }
  };

  return (
    <form onSubmit={(event) => void save(event)} noValidate>
      <div className="grid gap-3 p-3">
        <PopoverTitle id={titleId} className="font-medium">
          {t("tasks.labels.editTitle")}
        </PopoverTitle>
        <Input
          autoFocus
          aria-label={t("tasks.labels.name")}
          aria-describedby={hintId}
          aria-invalid={error ? true : undefined}
          value={name}
          maxLength={maximumNameLength}
          autoComplete="off"
          spellCheck={false}
          className="h-8 min-h-0"
          onChange={(event) => {
            setName(event.target.value);
            setError(null);
          }}
        />
        <SwatchGroup
          label={t("tasks.labels.color")}
          shape="round"
          swatches={labelColors.map((candidate, index) => ({ value: candidate, label: t("tasks.labels.colorOption", { number: index + 1 }) }))}
          value={labelColors.find((candidate) => sameColor(candidate, color)) ?? null}
          onChange={(candidate) => {
            setColor(candidate);
            setError(null);
          }}
        />
        <div id={hintId} className="text-xs">
          {error ? (
            <p role="alert" className="text-destructive">
              {error}
            </p>
          ) : (
            <p className="text-muted-foreground">{usage === null ? t("tasks.labels.usedByUnknown") : t("tasks.labels.usedBy", { count: usage })}</p>
          )}
        </div>
      </div>
      <div className="flex items-center justify-between gap-2 px-3 pb-3">
        <Button type="button" size="sm" variant="outline" disabled={busy} onClick={onDelete}>
          {t("tasks.labels.delete")}
        </Button>
        <div className="flex items-center gap-1.5">
          <Button type="button" size="sm" variant="ghost" disabled={busy} onClick={onBack}>
            {t("tasks.labels.back")}
          </Button>
          <Button type="submit" size="sm" variant="default" loading={busy}>
            {t("tasks.labels.save")}
          </Button>
        </div>
      </div>
    </form>
  );
}

export function LabelPicker({ repository, value, onChange, known = [], showNames = false, size = "sm", align = "start", variant = "ghost", side = "bottom", className }: LabelPickerProps) {
  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [editing, setEditing] = useState<TaskLabel | null>(null);
  const [deleting, setDeleting] = useState<TaskLabel | null>(null);
  const input = useRef<HTMLInputElement>(null);
  const list = useRef<HTMLDivElement>(null);
  useSearchShortcut(input);
  useFlipList(list, query.trim());
  const stored = useStore(labelsStore)[repository.id];
  const labels = useMemo(() => stored ?? [], [stored]);
  const usage = useLabelUsage(repository.id);
  const id = `task-labels-${repository.id}`;
  const titleId = `${id}-title`;
  const hintId = `${id}-hint`;
  const name = query.trim();
  const needle = name.toLowerCase();
  const matches = labels.filter((label) => label.name.toLowerCase().includes(needle));
  const exact = labels.find((label) => label.name === name);
  const creatable = name !== "" && exact === undefined;

  useEffect(() => {
    if (!labelsStore.get()[repository.id]) {
      void loadLabels(repository.id).catch(() => undefined);
    }
  }, [repository.id]);

  const colorOf = (labelName: string) => labels.find((label) => label.name === labelName)?.color ?? known.find((label) => label.name === labelName)?.color ?? fallbackColor;

  const changeOpen = (next: boolean) => {
    if (busy) {
      return;
    }

    if (next) {
      setQuery("");
      setError(null);
      setEditing(null);
      void loadLabels(repository.id).catch(() => undefined);
    }
    setOpen(next);
  };

  const toggle = (label: TaskLabel) => {
    onChange(value.includes(label.name) ? value.filter((candidate) => candidate !== label.name) : [...value, label.name]);
  };

  const create = async () => {
    setBusy(true);
    setError(null);
    try {
      const unused = labelColors.find((color) => !labels.some((label) => sameColor(label.color, color)));
      const label = await createLabel(repository.id, name, unused ?? labelColors[labels.length % labelColors.length]);
      onChange([...value, label.name]);
      setQuery("");
    } catch (problem) {
      setError(problemText(problem, t("tasks.labels.createFailed")));
    } finally {
      setBusy(false);
      input.current?.focus();
    }
  };

  const submit = (event: FormEvent | KeyboardEvent<HTMLInputElement>) => {
    event.preventDefault();
    event.stopPropagation();
    if (busy) {
      return;
    }

    if (creatable) {
      void create();
      return;
    }

    if (exact) {
      toggle(exact);
      setQuery("");
      return;
    }

    input.current?.focus();
  };

  const focusRow = (index: number) => {
    const rows = list.current?.querySelectorAll<HTMLElement>("[data-label-row]");
    if (!rows || rows.length === 0) {
      return;
    }

    if (index < 0) {
      input.current?.focus();
      return;
    }

    rows[Math.min(index, rows.length - 1)].focus();
  };

  const saved = (before: TaskLabel, after: TaskLabel) => {
    if (before.name !== after.name && value.includes(before.name)) {
      onChange(value.map((candidate) => (candidate === before.name ? after.name : candidate)));
    }
    setEditing(null);
  };

  const remove = async (label: TaskLabel) => {
    setDeleting(null);
    try {
      await deleteLabel(repository.id, label.id);
      if (value.includes(label.name)) {
        onChange(value.filter((candidate) => candidate !== label.name));
      }
    } catch (problem) {
      reportFailure(problem);
    }
  };

  const hint = () => {
    if (error) {
      return (
        <p role="alert" className="text-destructive">
          {error}
        </p>
      );
    }

    if (creatable) {
      return <p className="text-muted-foreground">{t("tasks.labels.createHint", { name })}</p>;
    }

    if (labels.length === 0) {
      return <p className="text-muted-foreground">{t("tasks.labels.firstHint")}</p>;
    }

    return <p className="text-muted-foreground">{t("tasks.labels.selected", { count: value.length })}</p>;
  };

  const summary = value.length === 0 ? t("tasks.labels.none") : value.join(", ");

  return (
    <>
      <Popover open={open} onOpenChange={changeOpen}>
        <PopoverTrigger asChild>
          {showNames ? (
            <Button
              type="button"
              variant="ghost"
              aria-label={t("tasks.labels.trigger", { value: summary })}
              className={cn("h-auto min-h-8 w-full min-w-0 shrink flex-wrap justify-start gap-1.5 px-0 py-1 font-normal whitespace-normal hover:bg-transparent hover:shadow-none active:scale-100", className)}
            >
              {value.map((labelName) => (
                <Chip key={labelName} icon={<LabelDot color={colorOf(labelName)} />}>
                  {labelName}
                </Chip>
              ))}
              <span aria-hidden="true" className={cn("inline-flex size-6 items-center justify-center rounded-md text-muted-foreground transition-colors hover:bg-raised hover:text-text", open && "bg-raised text-text")}>
                <Plus className="size-3.5" />
              </span>
            </Button>
          ) : (
            <Button type="button" size={size} variant={open ? "secondary" : variant} aria-label={t("tasks.labels.trigger", { value: summary })} className={cn("min-w-0 font-normal", className)}>
              {value.length === 0 ? (
                <span className="text-muted-foreground">{t("tasks.labels.none")}</span>
              ) : (
                <>
                  <span aria-hidden="true" className="flex items-center gap-0.5">
                    {value.slice(0, 3).map((labelName) => (
                      <LabelDot key={labelName} color={colorOf(labelName)} />
                    ))}
                  </span>
                  <span className="truncate text-text">{value.length === 1 ? value[0] : t("tasks.labels.count", { count: value.length })}</span>
                </>
              )}
              <ChevronDown className="size-3" />
            </Button>
          )}
        </PopoverTrigger>
        <PopoverContent
          side={side}
          align={align}
          aria-labelledby={titleId}
          className="w-72 p-0"
          onClick={(event) => event.stopPropagation()}
          onEscapeKeyDown={(event) => {
            if (editing) {
              event.preventDefault();
              setEditing(null);
            }
          }}
        >
          {editing ? (
            <EditLabelView
              key={editing.id}
              label={editing}
              titleId={titleId}
              usage={usage(editing.id)}
              repositoryId={repository.id}
              onBack={() => setEditing(null)}
              onSaved={saved}
              onBusyChange={setBusy}
              onDelete={() => {
                setOpen(false);
                setDeleting(editing);
              }}
            />
          ) : (
            <form onSubmit={submit} noValidate>
              <div className="grid gap-2 p-3">
                <PopoverTitle id={titleId} className="font-medium">
                  {t("tasks.labels.title", { repository: repository.name })}
                </PopoverTitle>
                <Input
                  ref={input}
                  id={id}
                  autoFocus
                  aria-label={t("tasks.labels.search")}
                  aria-describedby={hintId}
                  aria-invalid={error ? true : undefined}
                  placeholder={t("tasks.labels.search")}
                  value={query}
                  maxLength={maximumNameLength}
                  autoComplete="off"
                  spellCheck={false}
                  className="h-8 min-h-0"
                  onChange={(event) => {
                    setQuery(event.target.value);
                    setError(null);
                  }}
                  onKeyDown={(event) => {
                    if (event.key === "ArrowDown") {
                      event.preventDefault();
                      focusRow(0);
                    }
                    if (event.key === "Enter" && !event.nativeEvent.isComposing && !event.metaKey && !event.ctrlKey) {
                      submit(event);
                    }
                  }}
                />
                {matches.length > 0 && (
                  <div ref={list} role="group" aria-labelledby={titleId} className="-mx-1 grid max-h-56 gap-0.5 overflow-auto p-px">
                    {matches.map((label, index) => (
                      <LabelRow
                        key={label.id}
                        label={label}
                        checked={value.includes(label.name)}
                        onToggle={() => toggle(label)}
                        onEdit={() => setEditing(label)}
                        onMove={(step) => focusRow(index + step)}
                      />
                    ))}
                  </div>
                )}
                <div id={hintId} className="text-xs">
                  {hint()}
                </div>
              </div>
              <div className="flex items-center justify-end gap-2 px-3 pb-3">
                {value.length > 0 && (
                  <Button type="button" size="sm" variant="ghost" className="mr-auto" disabled={busy} onClick={() => onChange([])}>
                    {t("tasks.labels.clear")}
                  </Button>
                )}
                <Button type="submit" size="sm" variant={creatable ? "default" : "outline"} loading={busy} disabled={!creatable}>
                  {t("tasks.labels.create")}
                </Button>
              </div>
            </form>
          )}
        </PopoverContent>
      </Popover>
      <ConfirmDialog
        open={deleting !== null}
        tone="danger"
        title={t("tasks.labels.deleteTitle", { name: deleting?.name ?? "" })}
        body={t("tasks.labels.deleteBody")}
        confirmLabel={t("tasks.labels.delete")}
        onConfirm={() => deleting && void remove(deleting)}
        onCancel={() => setDeleting(null)}
      />
    </>
  );
}
