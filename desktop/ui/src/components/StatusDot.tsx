import { useRef } from "react";
import { useEnterOnChange } from "@/lib/motion";
import { cn } from "@/lib/utils";
import type { SessionTone } from "../domain/lanes/sessionState";

interface StatusDotProps {
  tone: SessionTone;
  compact?: boolean;
  label?: string;
  className?: string;
}

const toneClasses: Record<SessionTone, string> = {
  live: "status-pulse bg-good",
  waiting: "bg-text shadow-[0_0_0_4px_var(--line-strong)]",
  idle: "bg-muted-foreground shadow-[0_0_0_4px_var(--surface-soft)]",
  observed: "bg-transparent shadow-[inset_0_0_0_2px_var(--info)]",
  failed: "bg-warn shadow-[0_0_0_4px_var(--warn-soft)]"
};

export function StatusDot({ tone, compact = false, label, className }: StatusDotProps) {
  const dot = useRef<HTMLElement>(null);
  useEnterOnChange(dot, tone, "fade");
  return (
    <i
      ref={dot}
      role={label ? "img" : undefined}
      aria-label={label}
      aria-hidden={label ? undefined : "true"}
      data-tone={tone}
      data-compact={compact || undefined}
      className={cn(
        "block flex-none rounded-full",
        compact ? "size-1.5" : "size-2",
        toneClasses[tone],
        compact && tone !== "observed" && "shadow-none",
        className
      )}
    />
  );
}
