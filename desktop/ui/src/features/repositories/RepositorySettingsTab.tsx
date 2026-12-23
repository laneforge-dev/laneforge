import { useEffect, useRef, useState, type FormEvent, type KeyboardEvent } from "react";
import { Copy, Plus, X } from "lucide-react";
import { toast } from "sonner";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { SettingsRow } from "@/components/settings/SettingsRow";
import { SettingsSection } from "@/components/settings/SettingsSection";
import { formatProblem, t } from "@/i18n";
import { ApiError } from "../../api/apiError";
import type { Repository, RepositoryTaskPrefix } from "../../api/types/repositories";
import { ConfirmDialog } from "../../components/ConfirmDialog";
import { InlineCode } from "../../components/Code";
import { EmptyState } from "../../components/EmptyState";
import { IconAction } from "../../components/IconAction";
import { fieldErrorText } from "../../components/Form";
import { PathText } from "../../components/PathText";
import { RemoveRepositoryDialog } from "../../components/repositories/RemoveRepositoryDialog";
import { Page } from "../../components/shell/Page";
import { copyLanePath } from "../../domain/radar/laneRowActions";
import { isValidPrefix, normalizePrefix } from "../../domain/tasks/taskInput";
import { addTaskPrefix, loadTaskPrefixes, makeDefaultTaskPrefix, removeTaskPrefix, taskPrefixesOf } from "../../domain/tasks/taskStore";
import { useRetainedValue } from "../../lib/useRetainedValue";

type FocusTarget = { kind: "remove"; prefix: string } | { kind: "add" };

function problemText(problem: unknown, fallback: string): string {
  return problem instanceof ApiError ? formatProblem(problem) : fallback;
}

function rangeText(prefix: string, first: number | null, last: number | null): { first: string; last: string } {
  return { first: `${prefix}-${first ?? 1}`, last: `${prefix}-${last ?? first ?? 1}` };
}

function removeBody(entry: RepositoryTaskPrefix, target: string | null): string {
  if (entry.taskCount === 0 || target === null) {
    return t("repositories.settings.prefixRemoveEmpty");
  }

  const range = rangeText(entry.prefix, entry.firstNumber, entry.lastNumber);
  return entry.taskCount === 1
    ? t("repositories.settings.prefixRemoveOne", { prefix: entry.prefix, key: range.first, target })
    : t("repositories.settings.prefixRemoveMany", { count: entry.taskCount, prefix: entry.prefix, first: range.first, last: range.last, target });
}

function usePrefixUsage(repository: Repository): RepositoryTaskPrefix[] {
  const prefixes = taskPrefixesOf(repository);
  const key = `${repository.taskPrefix ?? ""}|${prefixes.join(",")}`;
  const [usage, setUsage] = useState<RepositoryTaskPrefix[]>([]);

  useEffect(() => {
    let active = true;
    loadTaskPrefixes(repository.id).then(
      (loaded) => active && setUsage(loaded),
      () => undefined
    );
    return () => {
      active = false;
    };
  }, [repository.id, key]);

  const byPrefix = new Map(usage.map((entry) => [entry.prefix, entry]));
  return prefixes.map((prefix) => {
    const known = byPrefix.get(prefix);
    return { prefix, isDefault: prefix === repository.taskPrefix, taskCount: known?.taskCount ?? 0, firstNumber: known?.firstNumber ?? null, lastNumber: known?.lastNumber ?? null };
  });
}

function AddPrefixRow({ repository, existing, onDone }: { repository: Repository; existing: string[]; onDone: () => void }) {
  const [value, setValue] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const prefix = normalizePrefix(value);
  const inputId = `new-task-prefix-${repository.id}`;
  const errorId = `${inputId}-error`;

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (busy) {
      return;
    }

    if (!isValidPrefix(prefix)) {
      setError(t("tasks.prefix.invalid"));
      return;
    }

    if (existing.includes(prefix)) {
      setError(t("repositories.settings.prefixDuplicate", { prefix }));
      return;
    }

    setBusy(true);
    setError(null);
    try {
      await addTaskPrefix(repository.id, prefix);
      onDone();
    } catch (problem) {
      const field = problem instanceof ApiError ? fieldErrorText(problem, "prefix") : null;
      setError(field ?? problemText(problem, t("repositories.settings.prefixFailed")));
      setBusy(false);
    }
  };

  const cancelOnEscape = (event: KeyboardEvent<HTMLFormElement>) => {
    if (event.key === "Escape" && !busy) {
      event.preventDefault();
      event.stopPropagation();
      onDone();
    }
  };

  return (
    <form
      onSubmit={(event) => void submit(event)}
      onKeyDown={cancelOnEscape}
      noValidate
      className="grid grid-cols-[minmax(0,1fr)_auto] items-center gap-x-4 gap-y-1 border-b border-divider py-3 last:border-b-0"
    >
      <Input
        id={inputId}
        autoFocus
        aria-label={t("repositories.settings.prefixNew")}
        aria-invalid={error ? true : undefined}
        aria-describedby={error ? errorId : undefined}
        value={value}
        placeholder={t("tasks.prefix.placeholder")}
        autoComplete="off"
        spellCheck={false}
        maxLength={6}
        className="h-8 min-h-0 w-28 font-mono uppercase"
        onChange={(event) => {
          setValue(event.target.value);
          setError(null);
        }}
      />
      <div className="flex items-center justify-end gap-2">
        <IconAction label={t("common.cancel")} disabled={busy} onClick={onDone}>
          <X aria-hidden="true" />
        </IconAction>
        <IconAction type="submit" label={t("repositories.settings.prefixAdd")} loading={busy} disabled={prefix === ""}>
          <Plus aria-hidden="true" />
        </IconAction>
      </div>
      {error ? (
        <p id={errorId} role="alert" className="col-span-full text-xs text-destructive">
          {error}
        </p>
      ) : (
        <p className="col-span-full text-xs text-muted-foreground">{t("tasks.prefix.invalid")}</p>
      )}
    </form>
  );
}

function TaskPrefixList({ repository }: { repository: Repository }) {
  const rows = usePrefixUsage(repository);
  const [adding, setAdding] = useState(false);
  const [pending, setPending] = useState<RepositoryTaskPrefix | null>(null);
  const [removing, setRemoving] = useState(false);
  const shown = useRetainedValue(pending);
  const removeButtons = useRef(new Map<string, HTMLButtonElement>());
  const addButton = useRef<HTMLButtonElement>(null);
  const focusNext = useRef<FocusTarget | null>(null);
  const defaultPrefix = repository.taskPrefix ?? null;

  const focus = (target: FocusTarget) => {
    const element = target.kind === "add" ? addButton.current : removeButtons.current.get(target.prefix);
    element?.focus();
  };

  useEffect(() => {
    if (focusNext.current && pending === null) {
      const target = focusNext.current;
      focusNext.current = null;
      focus(target);
    }
  });

  const afterRemoval = (prefix: string): FocusTarget => {
    const index = rows.findIndex((row) => row.prefix === prefix);
    const neighbour = rows[index + 1] ?? rows[index - 1];
    return neighbour ? { kind: "remove", prefix: neighbour.prefix } : { kind: "add" };
  };

  const askRemove = (row: RepositoryTaskPrefix) => {
    if (row.isDefault && rows.length > 1) {
      toast.error(t("Task.PrefixIsDefault", { prefix: row.prefix }));
      return;
    }

    if (rows.length === 1 && row.taskCount > 0) {
      toast.error(t("Task.PrefixInUse"));
      return;
    }

    setPending(row);
  };

  const confirmRemove = async () => {
    if (!pending || removing) {
      return;
    }

    setRemoving(true);
    try {
      await removeTaskPrefix(repository.id, pending.prefix);
      focusNext.current = afterRemoval(pending.prefix);
    } catch (problem) {
      toast.error(problemText(problem, t("repositories.settings.prefixFailed")));
    } finally {
      setRemoving(false);
      setPending(null);
    }
  };

  const makeDefault = async (prefix: string) => {
    try {
      await makeDefaultTaskPrefix(repository.id, prefix);
      focusNext.current = { kind: "remove", prefix };
    } catch (problem) {
      toast.error(problemText(problem, t("repositories.settings.prefixFailed")));
    }
  };

  const finishAdding = () => {
    setAdding(false);
    focusNext.current = { kind: "add" };
  };

  const target = shown && !shown.isDefault ? defaultPrefix : null;

  return (
    <SettingsSection
      id="repository-settings-prefixes"
      variant="list"
      title={t("repositories.settings.prefixes")}
      description={t("repositories.settings.prefixesBody")}
      action={
        adding ? null : (
          <IconAction ref={addButton} label={t("repositories.settings.prefixAdd")} className="self-start" onClick={() => setAdding(true)}>
            <Plus aria-hidden="true" />
          </IconAction>
        )
      }
    >
      {rows.length === 0 && !adding && <EmptyState size="sm" title={t("repositories.settings.prefixEmpty")} />}
      {rows.map((row) => (
        <SettingsRow
          key={row.prefix}
          label={
            <span className="flex flex-wrap items-center gap-x-2 gap-y-1">
              <span className="font-mono">{row.prefix}</span>
              {row.isDefault && <Badge variant="secondary">{t("repositories.settings.prefixDefault")}</Badge>}
              <span className="font-normal text-muted-foreground">{t("repositories.settings.prefixTasks", { count: row.taskCount })}</span>
              {!row.isDefault && (
                <>
                  <span aria-hidden="true" className="font-normal text-muted-foreground">
                    ·
                  </span>
                  <Button
                    type="button"
                    variant="link"
                    size="xs"
                    aria-label={t("repositories.settings.prefixMakeDefaultNamed", { prefix: row.prefix })}
                    className="min-h-0 px-0 font-normal text-muted-foreground no-underline hover:text-text hover:underline"
                    onClick={() => void makeDefault(row.prefix)}
                  >
                    {t("repositories.settings.prefixMakeDefault")}
                  </Button>
                </>
              )}
            </span>
          }
        >
          <IconAction
            ref={(element: HTMLButtonElement | null) => {
              if (element) {
                removeButtons.current.set(row.prefix, element);
              } else {
                removeButtons.current.delete(row.prefix);
              }
            }}
            label={t("repositories.settings.prefixRemoveNamed", { prefix: row.prefix })}
            onClick={() => askRemove(row)}
          >
            <X aria-hidden="true" />
          </IconAction>
        </SettingsRow>
      ))}
      {adding && <AddPrefixRow repository={repository} existing={rows.map((row) => row.prefix)} onDone={finishAdding} />}
      <ConfirmDialog
        open={pending !== null}
        title={t("repositories.settings.prefixRemoveTitle", { prefix: shown?.prefix ?? "" })}
        body={shown ? removeBody(shown, target) : ""}
        confirmLabel={t("repositories.settings.prefixRemoveConfirm")}
        tone="danger"
        busy={removing}
        onConfirm={() => void confirmRemove()}
        onCancel={() => setPending(null)}
        onCloseAutoFocus={(event) => {
          const next = focusNext.current;
          if (next) {
            event.preventDefault();
            focusNext.current = null;
            focus(next);
          }
        }}
      />
    </SettingsSection>
  );
}

export function RepositorySettingsTab({ repository }: { repository: Repository }) {
  const [removing, setRemoving] = useState<Repository | null>(null);

  return (
    <Page className="mx-auto grid w-full max-w-[720px] gap-8 py-6">
      <TaskPrefixList repository={repository} />
      <SettingsSection id="repository-settings-general" variant="list" title={t("repositories.settings.general")}>
        <SettingsRow label={t("repositories.settings.baseBranch")} description={t("repositories.settings.baseBranchBody")}>
          <InlineCode>{repository.baseBranch}</InlineCode>
        </SettingsRow>
        <SettingsRow label={t("repositories.settings.path")} description={t("repositories.settings.pathBody")}>
          <PathText path={repository.path} fullPath={repository.path} className="max-w-[320px] text-[12.5px] text-muted-foreground" />
          <IconAction label={t("repositories.settings.copyPath")} onClick={() => void copyLanePath(repository.path)}>
            <Copy aria-hidden="true" />
          </IconAction>
        </SettingsRow>
      </SettingsSection>
      <SettingsSection id="repository-settings-remove" variant="list" title={t("repositories.settings.remove")}>
        <SettingsRow label={t("repositories.settings.removeNamed")} description={t("repositories.settings.removeBody")}>
          <Button size="sm" variant="destructive" onClick={() => setRemoving(repository)}>
            {t("repositories.settings.removeAction")}
          </Button>
        </SettingsRow>
      </SettingsSection>
      <RemoveRepositoryDialog repository={removing} onClose={() => setRemoving(null)} />
    </Page>
  );
}
