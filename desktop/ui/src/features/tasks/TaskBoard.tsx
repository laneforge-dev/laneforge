import { useRef, useState, type DragEvent } from "react";
import { Plus } from "lucide-react";
import { Button } from "@/components/ui/button";
import { t } from "@/i18n";
import { useFlipList } from "@/lib/motion";
import { cn } from "@/lib/utils";
import type { TaskContract, TaskStatus } from "../../api/types/tasks";
import type { LaneEntry } from "../../domain/lanes/laneModel";
import { taskStatusLabel } from "../../domain/tasks/taskLabels";
import { columnTasks, dropIndex, rankNeighbours } from "../../domain/tasks/taskOrder";
import { moveTask } from "../../domain/tasks/taskStore";
import { archiveAfterDays } from "../../domain/tasks/taskRetention";
import { TaskCard, taskDragType } from "./TaskCard";
import { TaskStatusIcon } from "./taskParts";
import { useHorizontalOverflow } from "./useHorizontalOverflow";
import { Hint } from "../../components/Hint";

export const boardStatuses: TaskStatus[] = ["backlog", "todo", "in-progress", "review", "done"];

interface DropTarget {
  status: TaskStatus;
  beforeTaskId: string | null;
}

interface TaskBoardProps {
  tasks: TaskContract[];
  allTasks: TaskContract[];
  showCancelled: boolean;
  lanes: Map<string, LaneEntry>;
  repositoryNames?: Map<string, string>;
  onOpen: (task: TaskContract) => void;
  onStartLane: (task: TaskContract) => void;
  onNewTask: (status: TaskStatus) => void;
}

export function TaskBoard({ tasks, allTasks, showCancelled, lanes, repositoryNames, onOpen, onStartLane, onNewTask }: TaskBoardProps) {
  const [dragId, setDragId] = useState<string | null>(null);
  const [drop, setDrop] = useState<DropTarget | null>(null);
  const statuses: TaskStatus[] = showCancelled ? [...boardStatuses, "cancelled"] : boardStatuses;
  const scroller = useRef<HTMLDivElement>(null);
  const overflow = useHorizontalOverflow(scroller, statuses.length);
  useFlipList(scroller, tasks, { staggerOnEnter: true });

  const finishDrag = () => {
    setDragId(null);
    setDrop(null);
  };

  const onDrop = (event: DragEvent, status: TaskStatus) => {
    event.preventDefault();
    const taskId = event.dataTransfer.getData(taskDragType) || dragId;
    const target = drop?.status === status ? drop.beforeTaskId : null;
    finishDrag();
    if (!taskId) {
      return;
    }

    const column = columnTasks(allTasks, status);
    const index = dropIndex(column, taskId, target);
    if (column.findIndex((task) => task.id === taskId) === index) {
      return;
    }

    void moveTask(taskId, status, rankNeighbours(column, taskId, index));
  };

  return (
    <div className="relative flex min-h-0 flex-1">
      <div ref={scroller} role="group" aria-label={t("tasks.board.label")} className="grid min-h-0 min-w-0 flex-1 auto-cols-[minmax(140px,1fr)] grid-flow-col gap-2.5 overflow-x-auto px-6 py-4 [scrollbar-width:thin]">
        {statuses.map((status) => {
          const column = columnTasks(tasks, status);
          const active = dragId !== null && drop?.status === status;
          return (
            <section
              key={status}
              aria-label={taskStatusLabel(status)}
              data-status={status}
              data-flip-group={status}
              onDragOver={(event) => {
                if (dragId === null && !Array.from(event.dataTransfer.types).includes(taskDragType)) {
                  return;
                }
                event.preventDefault();
                event.dataTransfer.dropEffect = "move";
                if (drop?.status !== status || (drop.beforeTaskId !== null && !column.some((task) => task.id === drop.beforeTaskId))) {
                  setDrop({ status, beforeTaskId: null });
                }
              }}
              onDragLeave={(event) => {
                if (!event.currentTarget.contains(event.relatedTarget as Node | null)) {
                  setDrop(null);
                }
              }}
              onDrop={(event) => onDrop(event, status)}
              className={cn("flex min-h-0 flex-col gap-2 overflow-y-auto rounded-md bg-surface/50 p-1.5 transition-colors", active && "bg-surface ring-1 ring-line-strong")}
            >
              <div className="@container/column flex h-7 flex-none items-center gap-1 px-0.5 text-[12px]">
                <TaskStatusIcon status={status} className="@max-[156px]/column:hidden" />
                <h3 className="min-w-0 truncate font-semibold">{taskStatusLabel(status)}</h3>
                <span className="text-muted-foreground tabular-nums">{column.length}</span>
                <Hint label={t("tasks.board.newIn", { status: taskStatusLabel(status) })}>
                  <Button size="icon-xs" variant="ghost" className="-mr-1 ml-auto flex-none @max-[156px]/column:-mr-2" aria-label={t("tasks.board.newIn", { status: taskStatusLabel(status) })} onClick={() => onNewTask(status)}>
                    <Plus />
                  </Button>
                </Hint>
              </div>
              <div role="list" className="grid grid-cols-1 gap-2">
                {column.map((task) => (
                  <div
                    key={task.id}
                    className="grid grid-cols-1 gap-2"
                    onDragOver={(event) => {
                      if (dragId === null) {
                        return;
                      }
                      event.preventDefault();
                      event.stopPropagation();
                      const box = event.currentTarget.getBoundingClientRect();
                      const below = event.clientY > box.top + box.height / 2;
                      const next = below ? (column[column.indexOf(task) + 1]?.id ?? null) : task.id;
                      if (drop?.status !== status || drop.beforeTaskId !== next) {
                        setDrop({ status, beforeTaskId: next });
                      }
                    }}
                  >
                    {active && drop?.beforeTaskId === task.id && dragId !== task.id && <span aria-hidden="true" className="h-0.5 rounded-full bg-brand/70" />}
                    <TaskCard
                      task={task}
                      lanes={lanes}
                      repositoryName={repositoryNames?.get(task.repositoryId)}
                      dragging={dragId === task.id}
                      onOpen={() => onOpen(task)}
                      onStartLane={() => onStartLane(task)}
                      onDragStart={() => setDragId(task.id)}
                      onDragEnd={finishDrag}
                    />
                  </div>
                ))}
              </div>
              {active && drop?.beforeTaskId === null && <span aria-hidden="true" className="h-0.5 flex-none rounded-full bg-brand/70" />}
              {status === "done" && <span className="px-1 text-[11px] text-muted-foreground">{t("tasks.board.archivedAfter", { days: archiveAfterDays })}</span>}
            </section>
          );
        })}
      </div>
      <span aria-hidden="true" data-board-fade="before" className={cn("pointer-events-none absolute inset-y-0 left-0 w-16 bg-linear-to-r from-bg to-transparent transition-opacity", overflow.before ? "opacity-100" : "opacity-0")} />
      <span aria-hidden="true" data-board-fade="after" className={cn("pointer-events-none absolute inset-y-0 right-0 w-16 bg-linear-to-l from-bg to-transparent transition-opacity", overflow.after ? "opacity-100" : "opacity-0")} />
    </div>
  );
}
