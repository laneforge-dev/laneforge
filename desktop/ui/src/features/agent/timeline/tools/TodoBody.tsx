import { Circle, CircleCheck, CircleDot } from "lucide-react";
import { cn } from "@/lib/utils";
import type { ToolDetail } from "./ToolDetail";

const statusLabel = { pending: "Pending", in_progress: "In progress", completed: "Done" } as const;

interface TodoBodyProps {
  detail: Extract<ToolDetail, { kind: "todo" }>;
}

export function TodoBody({ detail }: TodoBodyProps) {
  return (
    <ul className="m-0 grid list-none gap-1 p-0 text-xs" aria-label="Plan">
      {detail.items.map((item, index) => {
        const Icon = item.status === "completed" ? CircleCheck : item.status === "in_progress" ? CircleDot : Circle;
        return (
          <li key={index} className="flex items-start gap-2">
            <Icon
              className={cn("mt-px size-3.5 flex-none", item.status === "completed" ? "text-good" : "text-muted-foreground")}
              aria-hidden="true"
            />
            <span className="sr-only">{statusLabel[item.status]}:</span>
            <span className={cn(item.status === "completed" && "text-muted-foreground line-through")}>{item.text}</span>
          </li>
        );
      })}
    </ul>
  );
}
