import { useRef, useState } from "react";
import { TruncatedText } from "@/components/TruncatedText";
import { ChevronRight, Plus } from "lucide-react";
import { StatusDot } from "@/components/StatusDot";
import { Button } from "@/components/ui/button";
import { Collapsible, CollapsibleContent, CollapsibleTrigger } from "@/components/ui/collapsible";
import { t } from "@/i18n";
import { useFlipList } from "@/lib/motion";
import { cn } from "@/lib/utils";
import { taskStatuses, type TaskContract, type TaskStatus } from "../../api/types/tasks";
import type { LaneEntry } from "../../domain/lanes/laneModel";
import { laneTone } from "../../domain/lanes/laneModel";
import { taskStatusLabel } from "../../domain/tasks/taskLabels";
import { columnTasks } from "../../domain/tasks/taskOrder";
import { TaskActionsMenu } from "./TaskMenus";
import { RowLabels } from "./RowLabels";
import { linkedLanes } from "./taskLanes";
import { LaneName } from "../../components/lanes/LaneName";
import { ChecklistProgress, NeedsYouBadge, PriorityIcon, TaskKeyText, TaskStatusIcon, needsYouReason } from "./taskParts";
import { Hint } from "../../components/Hint";
import { LaneStatusHint } from "../../components/lanes/LaneStatusHint";
import { sharedElementProps } from "../../router/routeTransition";
import { useScrollMemory } from "../../router/useScrollMemory";

interface TaskListProps {
  tasks: TaskContract[];
  collapsed: TaskStatus[];
  onCollapsedChange: (collapsed: TaskStatus[]) => void;
  lanes: Map<string, LaneEntry>;
  repositoryNames?: Map<string, string>;
  onOpen: (task: TaskContract) => void;
  onStartLane: (task: TaskContract) => void;
  onNewTask: (status: TaskStatus) => void;
}

function TaskRow({ task, lanes, repositoryName, onOpen, onStartLane }: { task: TaskContract; lanes: Map<string, LaneEntry>; repositoryName?: string; onOpen: () => void; onStartLane: () => void }) {
  const [menuOpen, setMenuOpen] = useState(false);
  const live = linkedLanes(task, lanes);
  const lane = live.at(0);
  const closed = task.status === "done" || task.status === "cancelled";
  return (
    <div
      role="listitem"
      tabIndex={0}
      data-task-row={task.id}
      data-flip-key={task.id}
      onClick={onOpen}
      onKeyDown={(event) => {
        if ((event.key === "Enter" || event.key === " ") && event.target === event.currentTarget) {
          event.preventDefault();
          onOpen();
        }
      }}
      onContextMenu={(event) => {
        event.preventDefault();
        setMenuOpen(true);
      }}
      className="group grid h-10 cursor-pointer grid-cols-[18px_64px_16px_minmax(120px,4fr)_minmax(0,1.5fr)_88px_minmax(0,2fr)_minmax(0,96px)_24px] items-center gap-3 mx-4 rounded-md px-2 text-[13px] outline-none transition-colors duration-fast hover:bg-raised focus-visible:bg-raised focus-ring-inset"
    >
      <PriorityIcon priority={task.priority} hint />
      <TaskKeyText task={task} />
      <TaskStatusIcon status={task.status} hint />
      <span className={cn("flex min-w-0 items-center gap-2", closed && "text-muted-foreground")}>
        <span className="min-w-0" {...sharedElementProps({ name: "task", taskId: task.id })}>
          <TruncatedText text={task.title} className="block" />
        </span>
        {task.needsYou && <NeedsYouBadge reason={needsYouReason(live)} />}
      </span>
      <RowLabels labels={task.labels} />
      <span className="flex justify-end">
        <ChecklistProgress done={task.checklist.done} total={task.checklist.total} />
      </span>
      <span className="flex min-w-0 items-center gap-1.5">
        {lane && (
          <>
            <LaneStatusHint lane={lane}>
              <StatusDot tone={laneTone(lane.status)} compact />
            </LaneStatusHint>
            <LaneName name={lane.name} branch={lane.isMain ? null : lane.branch} className="text-[12px]" />
          </>
        )}
        {live.length > 1 && (
          <Hint label={t("tasks.list.moreLanesHint", { lanes: live.slice(1).map((other) => other.name).join(", ") })}>
            <span data-more-lanes="" className="flex-none text-[11px] text-muted-foreground">{t("tasks.list.moreLanes", { count: live.length - 1 })}</span>
          </Hint>
        )}
      </span>
      <span className="truncate text-right text-xs text-muted-foreground">{repositoryName}</span>
      <span className="inline-flex">
        <TaskActionsMenu task={task} open={menuOpen} onOpenChange={setMenuOpen} onOpen={onOpen} onStartLane={onStartLane} lane={lane} />
      </span>
    </div>
  );
}

export function TaskList({ tasks, collapsed, onCollapsedChange, lanes, repositoryNames, onOpen, onStartLane, onNewTask }: TaskListProps) {
  const containerRef = useRef<HTMLDivElement>(null);
  useFlipList(containerRef, tasks, { staggerOnEnter: true });
  useScrollMemory(containerRef, "list");
  return (
    <div ref={containerRef} className="min-h-0 flex-1 overflow-auto">
      {taskStatuses.map((status) => {
        const rows = columnTasks(tasks, status);
        if (rows.length === 0) {
          return null;
        }

        const isCollapsed = collapsed.includes(status);
        return (
          <Collapsible key={status} asChild open={!isCollapsed} onOpenChange={() => onCollapsedChange(isCollapsed ? collapsed.filter((item) => item !== status) : [...collapsed, status])}>
            <section aria-label={taskStatusLabel(status)} data-flip-group={status}>
              <div data-flip-key={`status-${status}`} className="mt-2 flex h-9 items-center gap-2 px-6 text-[12px]">
                <CollapsibleTrigger asChild>
                  <Button size="xs" variant="ghost" className="-ml-2 gap-2 text-text">
                    <ChevronRight className={cn("size-3.5 text-muted-foreground transition-transform duration-base", !isCollapsed && "rotate-90")} />
                    <TaskStatusIcon status={status} />
                    <strong className="font-semibold">{taskStatusLabel(status)}</strong>
                    <span className="text-muted-foreground tabular-nums">{rows.length}</span>
                  </Button>
                </CollapsibleTrigger>
                <Hint label={t("tasks.board.newIn", { status: taskStatusLabel(status) })}>
                  <Button size="icon-xs" variant="ghost" className="ml-auto" aria-label={t("tasks.board.newIn", { status: taskStatusLabel(status) })} onClick={() => onNewTask(status)}>
                    <Plus />
                  </Button>
                </Hint>
              </div>
              <CollapsibleContent asChild>
                <div role="list">
                  {rows.map((task) => (
                    <TaskRow key={task.id} task={task} lanes={lanes} repositoryName={repositoryNames?.get(task.repositoryId)} onOpen={() => onOpen(task)} onStartLane={() => onStartLane(task)} />
                  ))}
                </div>
              </CollapsibleContent>
            </section>
          </Collapsible>
        );
      })}
    </div>
  );
}
