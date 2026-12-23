import { useEffect, useState, type FormEvent } from "react";
import { ChevronDown } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Popover, PopoverContent, PopoverTitle, PopoverTrigger } from "@/components/ui/popover";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import { ApiError } from "../../api/apiError";
import type { Repository } from "../../api/types/repositories";
import { isValidPrefix, normalizePrefix, suggestedPrefix } from "../../domain/tasks/taskInput";
import { addTaskPrefix, taskPrefixesOf, taskProblem } from "../../domain/tasks/taskStore";
import { fieldErrorText } from "../../components/Form";

interface TaskPrefixPickerProps {
  repository: Repository;
  align?: "start" | "center" | "end";
  className?: string;
  open?: boolean;
  onOpenChange?: (open: boolean) => void;
}

const examplePrefix = "API";

function problemText(problem: unknown): string {
  if (problem instanceof ApiError) {
    return fieldErrorText(problem, "prefix") ?? taskProblem(problem, t("tasks.prefix.failed"));
  }

  return taskProblem(problem, t("tasks.prefix.failed"));
}

function Unbroken({ text, parts }: { text: string; parts: string[] }) {
  const pattern = new RegExp(`(${parts.map((part) => part.replace(/[.*+?^${}()|[\]\\]/g, "\\$&")).join("|")})`);
  return text
    .split(pattern)
    .map((piece, index) => (parts.includes(piece) ? <span key={index} className="whitespace-nowrap">{piece}</span> : piece));
}

export function TaskPrefixPicker({ repository, align = "start", className, open: requestedOpen, onOpenChange }: TaskPrefixPickerProps) {
  const [ownOpen, setOwnOpen] = useState(false);
  const open = requestedOpen ?? ownOpen;
  const [value, setValue] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const prefix = normalizePrefix(value);
  const invalid = prefix !== "" && !isValidPrefix(prefix);
  const shown = prefix || examplePrefix;
  const id = `task-prefix-${repository.id}`;
  const hintId = `${id}-hint`;
  const titleId = `${id}-title`;
  const shownError = error ?? (invalid ? t("tasks.prefix.invalid") : null);

  useEffect(() => {
    if (open) {
      setValue(suggestedPrefix(repository.name));
      setError(null);
    }
  }, [open]);

  if (taskPrefixesOf(repository).length > 0) {
    return null;
  }

  const setOpen = (next: boolean) => {
    setOwnOpen(next);
    onOpenChange?.(next);
  };

  const changeOpen = (next: boolean) => {
    if (busy) {
      return;
    }

    setOpen(next);
  };

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    event.stopPropagation();
    if (busy) {
      return;
    }

    if (!isValidPrefix(prefix)) {
      setError(t("tasks.prefix.invalid"));
      return;
    }

    setBusy(true);
    setError(null);
    try {
      await addTaskPrefix(repository.id, prefix);
      setOpen(false);
    } catch (problem) {
      setError(problemText(problem));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Popover open={open} onOpenChange={changeOpen}>
      <PopoverTrigger asChild>
        <Button type="button" size="sm" variant={open ? "secondary" : "ghost"} aria-label={t("tasks.prefix.trigger", { value: t("tasks.prefix.none") })} className={cn("font-normal", className)}>
          <span className="text-muted-foreground">{t("tasks.prefix.none")}</span>
          <ChevronDown className="size-3" />
        </Button>
      </PopoverTrigger>
      <PopoverContent align={align} aria-labelledby={titleId} className="w-72 p-0">
        <form onSubmit={(event) => void submit(event)} noValidate>
          <div className="grid gap-2 p-3">
            <PopoverTitle id={titleId} className="font-medium">{t("tasks.prefix.title", { repository: repository.name })}</PopoverTitle>
            <Input
              id={id}
              autoFocus
              aria-label={t("tasks.prefix.label")}
              aria-describedby={hintId}
              aria-invalid={shownError ? true : undefined}
              value={value}
              placeholder={t("tasks.prefix.placeholder")}
              autoComplete="off"
              spellCheck={false}
              className="h-8 min-h-0 font-mono uppercase"
              onFocus={(event) => event.currentTarget.select()}
              onChange={(event) => {
                setValue(event.target.value);
                setError(null);
              }}
            />
            <div id={hintId} className="grid gap-1 text-xs">
              {shownError ? (
                <p role={error ? "alert" : undefined} className="text-destructive">
                  {shownError}
                </p>
              ) : (
                <p className="text-muted-foreground">
                  <Unbroken text={t("tasks.prefix.hint", { example: `${shown}-1`, next: `${shown}-2` })} parts={[`${shown}-1`, `${shown}-2`]} />
                </p>
              )}
            </div>
          </div>
          <div className="flex items-center justify-end gap-2 px-3 pb-3">
            <Button type="submit" size="sm" variant="default" loading={busy} disabled={prefix === "" || invalid}>
              {t("tasks.prefix.create")}
            </Button>
          </div>
        </form>
      </PopoverContent>
    </Popover>
  );
}
