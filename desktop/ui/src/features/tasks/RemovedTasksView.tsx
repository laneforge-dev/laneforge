import { useEffect, useRef, useState, type MouseEvent } from "react";
import { TruncatedText } from "@/components/TruncatedText";
import { ArrowLeft, RotateCcw, Trash2, XCircle } from "lucide-react";
import { toast } from "sonner";
import { Callout } from "@/components/Callout";
import { ConfirmDialog } from "@/components/ConfirmDialog";
import { EmptyState } from "@/components/EmptyState";
import { HeaderAction } from "@/components/HeaderAction";
import { IconAction } from "@/components/IconAction";
import { Topbar } from "@/components/shell/Topbar";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import type { TaskContract } from "../../api/types/tasks";
import { taskKey } from "../../domain/tasks/taskLabels";
import { emptyTaskTrash, loadArchivedTasks, loadTrashedTasks, purgeTask, taskProblem, trashArchivedTask } from "../../domain/tasks/taskStore";
import { restoreRemovedTask } from "./restoreRemovedTask";
import { openTask } from "./taskNavigation";
import { TaskKeyText } from "./taskParts";
import type { RemovedKind } from "./taskViewMemory";
import { usePageShortcut } from "../../lib/usePageShortcut";
import { archiveAfterDays, trashDays } from "../../domain/tasks/taskRetention";

export type { RemovedKind };

const day = 24 * 60 * 60 * 1000;

function daysLeft(deletedAt: string, now = Date.now()): number {
  return Math.max(0, Math.ceil((Date.parse(deletedAt) + trashDays * day - now) / day));
}

interface RemovedTasksViewProps {
  kind: RemovedKind;
  repositoryId: string | null;
  repositoryNames: Map<string, string>;
  embedded?: boolean;
  onBack: () => void;
}

type ListState = { items: TaskContract[]; nextCursor: string | null; loading: boolean; error: string | null };

type Confirmation = { kind: "purge"; task: TaskContract } | { kind: "empty" };

export function RemovedTasksView({ kind, repositoryId, repositoryNames, embedded = false, onBack }: RemovedTasksViewProps) {
  const [state, setState] = useState<ListState>({ items: [], nextCursor: null, loading: true, error: null });
  const [busy, setBusy] = useState<string | null>(null);
  const [confirmation, setConfirmation] = useState<Confirmation | null>(null);
  const [attempt, setAttempt] = useState(0);

  const clickedHere = useRef(false);

  const ignoreDoubleClickFromPreviousView = (event: MouseEvent) => {
    if (event.detail <= 1) {
      clickedHere.current = true;
    } else if (!clickedHere.current) {
      event.preventDefault();
      event.stopPropagation();
    }
  };

  const load = async (cursor?: string) => {
    setState((current) => ({ ...current, loading: true, error: null }));
    try {
      const page = kind === "archive" ? await loadArchivedTasks(repositoryId ?? undefined, cursor) : await loadTrashedTasks(repositoryId ?? undefined, cursor);
      const items = kind === "trash" && repositoryId ? page.items.filter((task) => task.repositoryId === repositoryId) : page.items;
      setState((current) => ({ items: cursor ? [...current.items, ...items] : items, nextCursor: page.nextCursor, loading: false, error: null }));
    } catch (error) {
      setState((current) => ({ ...current, loading: false, error: taskProblem(error, t("tasks.removed.loadFailed")) }));
    }
  };

  useEffect(() => {
    void load();
  }, [kind, repositoryId, attempt]);

  const drop = (taskId: string) => setState((current) => ({ ...current, items: current.items.filter((candidate) => candidate.id !== taskId) }));

  const restore = async (task: TaskContract) => {
    setBusy(task.id);
    try {
      await restoreRemovedTask(task);
      drop(task.id);
    } catch (error) {
      toast.error(taskProblem(error, t("tasks.toast.unknown")));
    } finally {
      setBusy(null);
    }
  };

  const moveToTrash = async (task: TaskContract) => {
    setBusy(task.id);
    try {
      await trashArchivedTask(task, () => setAttempt((current) => current + 1));
      drop(task.id);
    } catch (error) {
      toast.error(taskProblem(error, t("tasks.toast.unknown")));
    } finally {
      setBusy(null);
    }
  };

  const purge = async (task: TaskContract) => {
    setBusy(task.id);
    try {
      await purgeTask(task.id);
      drop(task.id);
    } catch (error) {
      toast.error(taskProblem(error, t("tasks.toast.unknown")));
    } finally {
      setBusy(null);
    }
  };

  const empty = async () => {
    setBusy("all");
    try {
      await emptyTaskTrash(repositoryId ?? undefined);
      setState({ items: [], nextCursor: null, loading: false, error: null });
    } catch (error) {
      toast.error(taskProblem(error, t("tasks.toast.unknown")));
    } finally {
      setBusy(null);
    }
  };

  const confirm = () => {
    const pending = confirmation;
    setConfirmation(null);
    if (pending?.kind === "purge") {
      void purge(pending.task);
    } else if (pending?.kind === "empty") {
      void empty();
    }
  };

  usePageShortcut({ key: "Backspace", shift: true }, () => setConfirmation({ kind: "empty" }), kind === "trash" && state.items.length > 0 && busy === null);

  const title = kind === "archive" ? t("tasks.archive.title") : t("tasks.trash.title");
  const subtitle = kind === "archive" ? t("tasks.archive.subtitle", { days: archiveAfterDays }) : t("tasks.trash.subtitle", { days: trashDays });
  const actions = kind === "trash" && state.items.length > 0 && (
    <HeaderAction label={t("tasks.trash.emptyTrash")} icon={<Trash2 aria-hidden="true" />} keys={["⇧", "⌫"]} loading={busy === "all"} disabled={busy !== null} onClick={() => setConfirmation({ kind: "empty" })} />
  );
  return (
    <div className="flex min-h-0 flex-1 flex-col" onClickCapture={ignoreDoubleClickFromPreviousView}>
      {embedded ? (
        <div className="flex min-h-[47px] items-center gap-2 px-6 py-2">
          <HeaderAction label={t("tasks.removed.back")} icon={<ArrowLeft aria-hidden="true" />} className="-ml-2" onClick={onBack} />
          <h3 className="flex-none text-[13px] font-semibold">{title}</h3>
          <p className="mr-auto min-w-0 truncate text-[12px] text-muted-foreground">{subtitle}</p>
          {actions}
        </div>
      ) : (
        <Topbar onBack={onBack} backLabel={t("tasks.removed.back")} title={title} subtitle={subtitle}>
          {actions}
        </Topbar>
      )}
      <div className="flex min-h-0 flex-1 flex-col overflow-auto" aria-busy={state.loading || undefined}>
        {state.error && (
          <Callout
            role="alert"
            tone="error"
            className="m-6"
            title={state.error}
            action={
              <Button size="xs" onClick={() => setAttempt((current) => current + 1)}>
                {t("tasks.retry")}
              </Button>
            }
          />
        )}
        {!state.loading && !state.error && state.items.length === 0 && (
          <EmptyState title={kind === "archive" ? t("tasks.archive.empty") : t("tasks.trash.empty")} body={kind === "archive" ? t("tasks.archive.emptyBody") : t("tasks.trash.emptyBody", { days: trashDays })} />
        )}
        <div role="list" aria-label={title} className="px-4 py-1">
          {state.items.map((task) => (
            <div
              key={task.id}
              role="listitem"
              tabIndex={0}
              aria-label={`${taskKey(task)} ${task.title}`}
              onClick={() => openTask(task.id)}
              onKeyDown={(event) => {
                if ((event.key === "Enter" || event.key === " ") && event.target === event.currentTarget) {
                  event.preventDefault();
                  openTask(task.id);
                }
              }}
              className="group grid h-11 cursor-pointer grid-cols-[72px_minmax(0,1fr)_140px_110px_auto] items-center gap-3 rounded-md px-2 text-[13px] outline-none transition-colors duration-fast hover:bg-raised focus-visible:bg-raised focus-ring-inset"
            >
              <TaskKeyText task={task} />
              <TruncatedText text={task.title} />
              <span className="truncate text-xs text-muted-foreground">{repositoryNames.get(task.repositoryId)}</span>
              <span className="text-xs text-muted-foreground">
                {task.deletedAt ? t("tasks.trash.daysLeft", { count: daysLeft(task.deletedAt) }) : t("tasks.archive.archived")}
              </span>
              <span className={cn("flex items-center gap-0.5 transition-opacity duration-fast group-focus-within:opacity-100 group-hover:opacity-100", busy !== task.id && "opacity-0")}>
                <IconAction
                  label={t("tasks.removed.restore")}
                  accessibleLabel={t("tasks.removed.restoreLabel", { key: taskKey(task) })}
                  loading={busy === task.id}
                  disabled={busy !== null}
                  onClick={(event) => {
                    event.stopPropagation();
                    void restore(task);
                  }}
                >
                  <RotateCcw aria-hidden="true" />
                </IconAction>
                {kind === "archive" && (
                  <IconAction
                    label={t("tasks.actions.trash")}
                    accessibleLabel={t("tasks.archive.trashLabel", { key: taskKey(task) })}
                    disabled={busy !== null}
                    onClick={(event) => {
                      event.stopPropagation();
                      void moveToTrash(task);
                    }}
                  >
                    <Trash2 aria-hidden="true" />
                  </IconAction>
                )}
                {kind === "trash" && (
                  <IconAction
                    label={t("tasks.trash.purge")}
                    accessibleLabel={t("tasks.trash.purgeLabel", { key: taskKey(task) })}
                    disabled={busy !== null}
                    onClick={(event) => {
                      event.stopPropagation();
                      setConfirmation({ kind: "purge", task });
                    }}
                  >
                    <XCircle aria-hidden="true" />
                  </IconAction>
                )}
              </span>
            </div>
          ))}
        </div>
        {state.loading && (
          <div className="grid gap-2 px-6 py-3">
            <Skeleton className="h-8" />
            <Skeleton className="h-8" />
          </div>
        )}
        {state.nextCursor && !state.loading && (
          <div className="px-6 py-3">
            <Button size="sm" variant="ghost" onClick={() => void load(state.nextCursor ?? undefined)}>
              {t("tasks.removed.loadMore")}
            </Button>
          </div>
        )}
      </div>
      <ConfirmDialog
        open={confirmation !== null}
        tone="danger"
        title={confirmation?.kind === "purge" ? t("tasks.trash.purgeTitle", { key: taskKey(confirmation.task) }) : t("tasks.trash.emptyTitle")}
        body={confirmation?.kind === "purge" ? t("tasks.trash.purgeBody") : state.nextCursor ? t("tasks.trash.emptyTrashBody") : t("tasks.trash.emptyTrashBodyCount", { count: state.items.length })}
        confirmLabel={confirmation?.kind === "purge" ? t("tasks.trash.purge") : t("tasks.trash.emptyTrash")}
        onConfirm={confirm}
        onCancel={() => setConfirmation(null)}
      />
    </div>
  );
}
