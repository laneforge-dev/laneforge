import { Circle, CircleCheck, CircleDashed, CircleDot, CircleSlash, GitPullRequest, type LucideIcon } from "lucide-react";
import { useRef } from "react";
import { useEnterOnChange } from "@/lib/motion";
import { cn } from "@/lib/utils";
import type { TaskStatus } from "../../api/types/tasks";
import { t } from "@/i18n";
import { taskStatusLabel } from "../../domain/tasks/taskLabels";
import { Hint } from "../Hint";

const statusIcons: Record<TaskStatus, { icon: LucideIcon; className: string }> = {
  backlog: { icon: CircleDashed, className: "text-muted-foreground" },
  todo: { icon: Circle, className: "text-muted-foreground" },
  "in-progress": { icon: CircleDot, className: "text-caution" },
  review: { icon: GitPullRequest, className: "text-info" },
  done: { icon: CircleCheck, className: "text-good" },
  cancelled: { icon: CircleSlash, className: "text-muted-foreground" }
};

export function TaskStatusIcon({ status, className, hint = false }: { status: TaskStatus; className?: string; hint?: boolean }) {
  const { icon: Icon, className: tone } = statusIcons[status];
  const element = useRef<SVGSVGElement>(null);
  useEnterOnChange(element, status, "fade");
  const icon = <Icon ref={element} role="img" aria-label={taskStatusLabel(status)} className={cn("size-3.5 flex-none", tone, className)} strokeWidth={2} />;
  if (!hint) {
    return icon;
  }

  return (
    <Hint label={t("tasks.status.hint", { status: taskStatusLabel(status) })}>
      <span data-task-status-hint="" className="inline-flex flex-none">
        {icon}
      </span>
    </Hint>
  );
}
