import type { ComponentProps, ReactNode } from "react";
import { cn } from "@/lib/utils";

interface EmptyStateProps extends Omit<ComponentProps<"div">, "title"> {
  title: string;
  body?: ReactNode;
  action?: ReactNode;
  size?: "default" | "sm";
}

export function EmptyState({ title, body, action, size = "default", className, ...props }: EmptyStateProps) {
  return (
    <div
      data-slot="empty-state"
      className={cn("m-auto grid max-w-[560px] justify-items-center text-center", size === "sm" ? "gap-1 px-3 py-6" : "gap-2 px-6 py-12", className)}
      {...props}
    >
      <h2 className={cn("font-medium text-text", size === "sm" ? "text-[13px]" : "text-sm")}>{title}</h2>
      {body && <p className="text-balance text-muted-foreground">{body}</p>}
      {action && <div className="mt-2 flex flex-wrap justify-center gap-2">{action}</div>}
    </div>
  );
}
