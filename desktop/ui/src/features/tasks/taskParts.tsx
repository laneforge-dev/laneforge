import type { ReactNode } from "react";
import { OctagonAlert, SignalHigh, SignalLow, SignalMedium, type LucideIcon } from "lucide-react";
import { StatusDot } from "@/components/StatusDot";
import { Badge } from "@/components/ui/badge";
import { Progress } from "@/components/ui/progress";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import type { TaskContract, TaskIssue, TaskLabel, TaskPriority, TaskProvenance } from "../../api/types/tasks";
import type { LaneEntry } from "../../domain/lanes/laneModel";
import { taskKey, taskPriorityLabel } from "../../domain/tasks/taskLabels";
import { Hint } from "@/components/Hint";

export { TaskStatusIcon } from "@/components/tasks/TaskStatusIcon";

const priorityIcons: Record<Exclude<TaskPriority, "none">, { icon: LucideIcon; className: string }> = {
  urgent: { icon: OctagonAlert, className: "text-destructive" },
  high: { icon: SignalHigh, className: "text-text" },
  medium: { icon: SignalMedium, className: "text-text" },
  low: { icon: SignalLow, className: "text-muted-foreground" }
};

function PriorityGlyph({ priority }: { priority: TaskPriority }) {
  if (priority === "none") {
    return (
      <span role="img" aria-label={taskPriorityLabel(priority)} className="inline-flex size-3.5 flex-none items-center justify-center text-[11px] leading-none text-muted-foreground">
        –
      </span>
    );
  }

  const { icon: Icon, className } = priorityIcons[priority];
  return <Icon role="img" aria-label={taskPriorityLabel(priority)} className={cn("size-3.5 flex-none", className)} strokeWidth={2.2} />;
}

export function PriorityIcon({ priority, hint = false }: { priority: TaskPriority; hint?: boolean }) {
  if (!hint) {
    return <PriorityGlyph priority={priority} />;
  }

  return (
    <Hint label={t("tasks.priority.hint", { priority: taskPriorityLabel(priority) })}>
      <span data-priority-hint="" className="inline-flex flex-none">
        <PriorityGlyph priority={priority} />
      </span>
    </Hint>
  );
}

export function LabelDot({ color }: { color: string }) {
  return <i aria-hidden="true" className="size-1.5 flex-none rounded-full ring-1 ring-text/40" style={{ background: color }} />;
}

export function LabelChip({ label, className }: { label: Pick<TaskLabel, "name" | "color">; className?: string }) {
  return (
    <Badge variant="secondary" className={cn("min-w-0 shrink gap-1.5 px-2 font-normal", className)} title={label.name}>
      <LabelDot color={label.color} />
      <span className="min-w-0 truncate leading-normal">{label.name}</span>
    </Badge>
  );
}

export function ChecklistProgress({ done, total }: { done: number; total: number }) {
  if (total === 0) {
    return null;
  }

  const label = t("tasks.checklist.progress", { done, total });
  return (
    <Hint label={label}>
      <span data-checklist-progress="" className="inline-flex items-center gap-1.5 text-[11px] text-muted-foreground tabular-nums">
        <Progress value={(done / total) * 100} aria-label={label} className="h-1 w-8" />
        {done}/{total}
      </span>
    </Hint>
  );
}

export function needsYouReason(lanes: Pick<LaneEntry, "name" | "status">[]): string {
  const waiting = lanes.filter((lane) => lane.status === "waiting").map((lane) => lane.name);
  return waiting.length > 0 ? t("tasks.needsYouHint.lanes", { lanes: waiting.join(", "), count: waiting.length }) : t("tasks.needsYouHint.generic");
}

export function NeedsYouBadge({ reason }: { reason?: string }) {
  const badge = (
    <Badge variant="secondary" className="gap-1.5" data-needs-you="">
      <StatusDot tone="waiting" compact />
      {t("tasks.needsYou")}
    </Badge>
  );
  return reason ? <Hint label={reason}>{badge}</Hint> : badge;
}

export function issueHint(issue: TaskIssue): string {
  const repository = /github\.com\/([^/]+\/[^/]+)\/issues\//.exec(issue.url)?.[1];
  return repository ? t("tasks.issueHint", { number: String(issue.number), repository }) : t("tasks.issueHintShort", { number: String(issue.number) });
}

export function TaskKeyText({ task, className }: { task: Pick<TaskContract, "key" | "number">; className?: string }) {
  return <span className={cn("font-mono text-[11.5px] whitespace-nowrap text-muted-foreground", className)}>{taskKey(task)}</span>;
}

export function Mono({ children, className }: { children: ReactNode; className?: string }) {
  return <span className={cn("font-mono text-[12.5px]", className)}>{children}</span>;
}

export function provenanceText(provenance: TaskProvenance, agentName: string): string {
  return provenance.laneName ? t("tasks.provenance", { agent: agentName, lane: provenance.laneName }) : t("tasks.provenanceAgent", { agent: agentName });
}
