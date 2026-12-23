import type { ComponentProps } from "react";
import { cn } from "@/lib/utils";

interface QuietCardProps extends ComponentProps<"article"> {
  compact?: boolean;
}

export function QuietCard({ compact = false, className, ...props }: QuietCardProps) {
  return (
    <article
      data-slot="quiet-card"
      className={cn("grid min-w-0 grid-cols-[minmax(0,1fr)] rounded-lg bg-raised/60", compact ? "gap-2 p-3" : "gap-3 p-3.5", className)}
      {...props}
    />
  );
}
