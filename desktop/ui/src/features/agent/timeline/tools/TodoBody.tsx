import { Circle, CircleCheck, CircleDot } from "lucide-react";
import { cn } from "@/lib/utils";
import { t, type MessageKey } from "@/i18n";
import type { ToolDetail } from "../../../../domain/timeline/tools/ToolDetail";

const statusLabel: Record<"pending" | "in_progress" | "completed", MessageKey> = {
  pending: "agent.timeline.todo.pending",
  in_progress: "agent.timeline.todo.inProgress",
  completed: "agent.timeline.todo.completed"
};

interface TodoBodyProps {
  detail: Extract<ToolDetail, { kind: "todo" }>;
}

export function TodoBody({ detail }: TodoBodyProps) {
  return (
    <ul className="m-0 grid list-none gap-1 p-0 text-xs" aria-label={t("agent.timeline.todo.label")}>
      {detail.items.map((item, index) => {
        const Icon = item.status === "completed" ? CircleCheck : item.status === "in_progress" ? CircleDot : Circle;
        return (
          <li key={index} className="flex items-start gap-2">
            <Icon
              className={cn("mt-px size-3.5 flex-none", item.status === "completed" ? "text-good" : "text-muted-foreground")}
              aria-hidden="true"
            />
            <span className="sr-only">{t("agent.timeline.todo.status", { status: t(statusLabel[item.status]) })}</span>
            <span className={cn(item.status === "completed" && "text-muted-foreground line-through")}>{item.text}</span>
          </li>
        );
      })}
    </ul>
  );
}
