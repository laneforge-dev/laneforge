import { useEffect, useMemo, useState } from "react";
import { Archive, Plus } from "lucide-react";
import { GitHubMark } from "@/components/icons/GitHubMark";
import { EmptyState } from "@/components/EmptyState";
import { HeaderAction } from "@/components/HeaderAction";
import { Segmented } from "@/components/Segmented";
import { Topbar } from "@/components/shell/Topbar";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { t } from "@/i18n";
import type { TaskContract, TaskStatus } from "../../api/types/tasks";
import { emptyTaskFilter, filterTasks, isFiltered, labelColor, labelNames } from "../../domain/tasks/taskFilter";
import { hasArchivedTasks, loadTasks, useTasks } from "../../domain/tasks/taskStore";
import { useStore } from "../../state/createStore";
import { repositoriesStore } from "../../state/stores";
import { ImportIssuesDialog } from "./ImportIssuesDialog";
import { NewTaskDialog } from "./NewTaskDialog";
import type { NewTaskRequest } from "../../domain/tasks/newTask";
import { RemovedTasksView } from "./RemovedTasksView";
import { StartLaneDialog } from "./StartLaneDialog";
import { TaskBoard, boardStatuses } from "./TaskBoard";
import { TaskFilterBar } from "./TaskFilterBar";
import { TaskList } from "./TaskList";
import { TaskPrefixPicker } from "./TaskPrefixPicker";
import { openTask } from "./taskNavigation";
import { useLaneLookup } from "./taskLanes";
import { useRememberedState, type RemovedKind, type TasksView } from "./taskViewMemory";

export type { TasksView };

interface TasksWorkspaceProps {
  repositoryId?: string;
  removed?: RemovedKind | null;
  onRemovedChange?: (kind: RemovedKind | null) => void;
}

const archiveShortcut = "a";
const trashShortcut = "x";

function isTyping(target: EventTarget | null): boolean {
  return target instanceof HTMLElement && (target.isContentEditable || ["INPUT", "TEXTAREA", "SELECT"].includes(target.tagName) || target.closest("[role=dialog],[role=menu]") !== null);
}

function BoardSkeleton() {
  return (
    <div role="status" aria-label={t("tasks.loading")} className="grid flex-1 auto-cols-[minmax(160px,1fr)] grid-flow-col gap-3 px-6 py-4">
      {boardStatuses.map((status) => (
        <div key={status} className="grid content-start gap-2 rounded-md bg-surface/50 p-2">
          <Skeleton className="h-6 w-24" />
          <Skeleton className="h-20" />
          <Skeleton className="h-16" />
        </div>
      ))}
    </div>
  );
}

export function TasksWorkspace({ repositoryId, removed: routedRemoved, onRemovedChange }: TasksWorkspaceProps) {
  const state = useTasks();
  const repositories = useStore(repositoriesStore);
  const lanes = useLaneLookup();
  const [view, setView] = useRememberedState(repositoryId, "view");
  const [filter, setFilter] = useRememberedState(repositoryId, "filter");
  const [collapsed, setCollapsed] = useRememberedState(repositoryId, "collapsed");
  const [rememberedRemoved, setRememberedRemoved] = useRememberedState(repositoryId, "removed");
  const routed = onRemovedChange !== undefined;
  const removed = routed ? (routedRemoved ?? null) : rememberedRemoved;
  const setRemoved = routed ? onRemovedChange : setRememberedRemoved;
  const [newTask, setNewTask] = useState<NewTaskRequest | null>(null);
  const [startLane, setStartLane] = useState<TaskContract | null>(null);
  const [importing, setImporting] = useState(false);
  const fixed = repositoryId !== undefined;
  const scopedRepository = repositories.find((candidate) => candidate.id === (fixed ? repositoryId : filter.repositoryId));
  const allTasks = useMemo(() => Object.values(state.byId), [state.byId]);
  const scoped = useMemo(() => (filter.repositoryId ? allTasks.filter((task) => task.repositoryId === filter.repositoryId) : allTasks), [allTasks, filter.repositoryId]);
  const visible = useMemo(() => filterTasks(scoped, filter), [scoped, filter]);
  const repositoryNames = useMemo(() => new Map(repositories.map((candidate) => [candidate.id, candidate.name])), [repositories]);
  const labels = useMemo(() => labelNames(scoped).map((name) => ({ name, color: labelColor(scoped, name) ?? "var(--muted-foreground)" })), [scoped]);
  const open = scoped.filter((task) => task.status !== "done" && task.status !== "cancelled").length;
  const done = scoped.filter((task) => task.status === "done").length;

  useEffect(() => {
    setFilter((current) => ({ ...current, repositoryId: repositoryId ?? null }));
  }, [repositoryId]);

  const empty = state.loaded && scoped.length === 0;
  const showFilters = !empty || isFiltered(filter) || (!fixed && allTasks.length > 0);
  const [archived, setArchived] = useState(false);

  useEffect(() => {
    if (!empty) {
      setArchived(false);
      return;
    }

    let active = true;
    hasArchivedTasks(filter.repositoryId ?? undefined).then(
      (found) => active && setArchived(found),
      () => active && setArchived(false)
    );
    return () => {
      active = false;
    };
  }, [empty, filter.repositoryId]);

  const requestNewTask = (status: TaskStatus = "backlog") => setNewTask({ repositoryId: filter.repositoryId, status });

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      const plain = !event.repeat && !event.shiftKey && !event.metaKey && !event.ctrlKey && !event.altKey && !isTyping(event.target) && newTask === null && removed === null && !importing;
      if (!plain) {
        return;
      }
      if (event.key === archiveShortcut) {
        event.preventDefault();
        setRemoved("archive");
        return;
      }
      if (event.key === trashShortcut) {
        event.preventDefault();
        setRemoved("trash");
        return;
      }
      if (repositories.length === 0) {
        return;
      }
      if (event.key === "c") {
        event.preventDefault();
        requestNewTask();
      } else if (event.key === "i") {
        event.preventDefault();
        setImporting(true);
      }
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  });

  if (removed) {
    return <RemovedTasksView kind={removed} repositoryId={filter.repositoryId} repositoryNames={repositoryNames} embedded={fixed} onBack={() => setRemoved(null)} />;
  }

  const showRepository = !fixed && filter.repositoryId === null;
  const actions = (
    <>
      <Segmented
        label={t("tasks.view.label")}
        value={view}
        onChange={setView}
        options={[
          { value: "board", label: t("tasks.view.board") },
          { value: "list", label: t("tasks.view.list") }
        ]}
      />
      <HeaderAction label={t("tasks.import.open")} icon={<GitHubMark aria-hidden="true" />} keys={["I"]} onClick={() => setImporting(true)} disabled={repositories.length === 0} />
      <HeaderAction primary label={t("tasks.new.open")} icon={<Plus aria-hidden="true" />} keys={["C"]} onClick={() => requestNewTask()} disabled={repositories.length === 0} />
    </>
  );

  let body;
  if (repositories.length === 0 && !fixed) {
    body = <EmptyState title={t("tasks.empty.noRepositories")} body={t("tasks.empty.noRepositoriesBody")} />;
  } else if (state.error && !state.loaded) {
    body = (
      <EmptyState
        title={t("tasks.loadFailed")}
        body={<span role="alert">{state.error}</span>}
        action={
          <Button size="sm" onClick={() => void loadTasks()}>
            {t("tasks.retry")}
          </Button>
        }
      />
    );
  } else if (!state.loaded) {
    body = <BoardSkeleton />;
  } else if (scoped.length === 0) {
    body = (
      <EmptyState
        title={archived ? t("tasks.empty.noOpen") : t("tasks.empty.title")}
        body={archived ? t("tasks.empty.noOpenBody") : t("tasks.empty.body")}
        action={
          <span className="flex items-center gap-2">
            <Button size="sm" onClick={() => requestNewTask()}>
              <Plus />
              {t("tasks.new.open")}
            </Button>
            {archived && (
              <Button size="sm" variant="ghost" onClick={() => setRemoved("archive")}>
                <Archive />
                {t("tasks.empty.openArchive")}
              </Button>
            )}
          </span>
        }
      />
    );
  } else if (visible.length === 0 && isFiltered(filter)) {
    body = (
      <EmptyState
        title={t("tasks.empty.filtered")}
        body={t("tasks.empty.filteredBody")}
        action={
          <Button size="sm" onClick={() => setFilter({ ...emptyTaskFilter, repositoryId: filter.repositoryId })}>
            {t("filters.clearAll")}
          </Button>
        }
      />
    );
  } else if (view === "board") {
    body = (
      <TaskBoard
        tasks={visible}
        allTasks={allTasks}
        showCancelled={(fixed ? scoped : allTasks).some((task) => task.status === "cancelled")}
        lanes={lanes}
        repositoryNames={showRepository ? repositoryNames : undefined}
        onOpen={(task) => openTask(task.id)}
        onStartLane={setStartLane}
        onNewTask={requestNewTask}
      />
    );
  } else {
    body = (
      <TaskList tasks={visible} collapsed={collapsed} onCollapsedChange={setCollapsed} lanes={lanes} repositoryNames={showRepository ? repositoryNames : undefined} onOpen={(task) => openTask(task.id)} onStartLane={setStartLane} onNewTask={requestNewTask} />
    );
  }

  return (
    <div className="flex min-h-0 flex-1 flex-col">
      {!fixed && (
        <Topbar title={t("tasks.title")} subtitle={state.loaded && t("tasks.subtitle", { open, done, repositories: repositories.length })}>
          {actions}
        </Topbar>
      )}
      <TaskFilterBar
        filter={filter}
        onChange={setFilter}
        key={showFilters ? "filters" : "actions"}
        filtering={showFilters}
        repositories={fixed ? null : repositories}
        prefixPicker={scopedRepository && <TaskPrefixPicker repository={scopedRepository} />}
        labels={labels}
        onArchive={() => setRemoved("archive")}
        onTrash={() => setRemoved("trash")}
        summary={fixed && state.loaded && <span className="mr-1.5 text-[12px] whitespace-nowrap text-muted-foreground">{t("tasks.summary", { open, done })}</span>}
        trailing={fixed && <span className="ml-2 flex items-center gap-2">{actions}</span>}
      />
      {body}
      <NewTaskDialog request={newTask} onClose={() => setNewTask(null)} />
      <StartLaneDialog task={startLane} onClose={() => setStartLane(null)} />
      <ImportIssuesDialog open={importing} repositoryId={filter.repositoryId} onClose={() => setImporting(false)} />
    </div>
  );
}
