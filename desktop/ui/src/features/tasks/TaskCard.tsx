import { useState, type DragEvent, type KeyboardEvent } from "react";
import { StatusDot } from "@/components/StatusDot";
import { TruncatedText } from "@/components/TruncatedText";
import { Badge } from "@/components/ui/badge";
import { AnimatedValue } from "@/components/motion";
import { Card } from "@/components/ui/card";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import type { TaskContract } from "../../api/types/tasks";
import type { LaneEntry } from "../../domain/lanes/laneModel";
import { laneStatusLabel, laneTone } from "../../domain/lanes/laneModel";
import { taskKey } from "../../domain/tasks/taskLabels";
import { TaskActionsMenu } from "./TaskMenus";
import { linkedLanes } from "./taskLanes";
import { useAgentLabel } from "../../domain/agentCatalog/agentCatalogStore";
import { LaneName } from "../../components/lanes/LaneName";
import { ChecklistProgress, LabelChip, NeedsYouBadge, PriorityIcon, TaskKeyText, issueHint, needsYouReason, provenanceText } from "./taskParts";
import { Hint } from "../../components/Hint";
import { LaneStatusHint } from "../../components/lanes/LaneStatusHint";
import { sharedElementProps } from "../../router/routeTransition";

interface TaskCardProps {
  task: TaskContract;
  lanes: Map<string, LaneEntry>;
  repositoryName?: string;
  dragging: boolean;
  onOpen: () => void;
  onStartLane: () => void;
  onDragStart: () => void;
  onDragEnd: () => void;
}

export const taskDragType = "application/x-laneforge-task";

export function TaskCard({ task, lanes, repositoryName, dragging, onOpen, onStartLane, onDragStart, onDragEnd }: TaskCardProps) {
  const agentLabel = useAgentLabel();
  const [menuOpen, setMenuOpen] = useState(false);
  const linked = linkedLanes(task, lanes);
  const closed = task.status === "done" || task.status === "cancelled";
  const provenance = task.createdBy ?? null;

  const onKeyDown = (event: KeyboardEvent) => {
    if (event.target !== event.currentTarget) {
      return;
    }

    if (event.key === "Enter" || event.key === " ") {
      event.preventDefault();
      onOpen();
    }
  };

  return (
    <Card
      role="listitem"
      tabIndex={0}
      draggable
      data-task-card={task.id}
      data-flip-key={task.id}
      aria-label={`${taskKey(task)} ${task.title}`}
      onDragStart={(event: DragEvent) => {
        event.dataTransfer.effectAllowed = "move";
        event.dataTransfer.setData(taskDragType, task.id);
        event.dataTransfer.setData("text/plain", task.id);
        onDragStart();
      }}
      onDragEnd={onDragEnd}
      onClick={onOpen}
      onKeyDown={onKeyDown}
      onContextMenu={(event) => {
        event.preventDefault();
        setMenuOpen(true);
      }}
      className={cn(
        "group min-w-0 cursor-grab gap-2 px-3 py-2.5 outline-none transition-colors duration-fast hover:bg-raised focus-visible:bg-raised focus-ring-inset active:cursor-grabbing",
        dragging && "scale-[0.98] opacity-40"
      )}
    >
      <div className="flex items-center gap-2">
        <TaskKeyText task={task} />
        {task.needsYou && <NeedsYouBadge reason={needsYouReason(linked)} />}
        <span className="ml-auto flex items-center gap-1">
          <span className="inline-flex">
            <TaskActionsMenu task={task} open={menuOpen} onOpenChange={setMenuOpen} onOpen={onOpen} onStartLane={onStartLane} lane={linked.at(0)} />
          </span>
          <PriorityIcon priority={task.priority} hint />
        </span>
      </div>
      <span data-task-title="" className={cn("block min-w-0 text-[13px] leading-snug", closed && "text-muted-foreground")} {...sharedElementProps({ name: "task", taskId: task.id })}>
        <TruncatedText text={task.title} className="block" />
      </span>
      {(task.labels.length > 0 || task.checklist.total > 0 || task.issue || repositoryName) && (
        <div className="flex min-w-0 flex-wrap items-center gap-1.5">
          {task.labels.map((label) => (
            <LabelChip key={label.id} label={label} />
          ))}
          <ChecklistProgress done={task.checklist.done} total={task.checklist.total} />
          {task.issue && (
            <Hint label={issueHint(task.issue)}>
              <Badge variant="secondary" data-task-issue="">
                {t("tasks.issueNumber", { number: task.issue.number })}
              </Badge>
            </Hint>
          )}
          {repositoryName && <span className="ml-auto truncate text-[11px] text-muted-foreground">{repositoryName}</span>}
        </div>
      )}
      {linked.length > 0 && (
        <div className="grid grid-cols-1 gap-1 pt-0.5">
          {linked.map((lane) => (
            <span key={lane.id} className="flex min-w-0 items-center gap-2 text-[11.5px]">
              <LaneStatusHint lane={lane}>
                <StatusDot tone={laneTone(lane.status)} compact />
              </LaneStatusHint>
              <LaneName name={lane.name} branch={lane.isMain ? null : lane.branch} className="text-[11.5px]" />
              {lane.status !== "waiting" && (
                <AnimatedValue value={lane.status} motion="fade" className="truncate text-muted-foreground">
                  {laneStatusLabel(lane.status)}
                </AnimatedValue>
              )}
            </span>
          ))}
        </div>
      )}
      {provenance && <span className="text-[11px] wrap-anywhere text-muted-foreground">{provenanceText(provenance, agentLabel(provenance.agent))}</span>}
    </Card>
  );
}
