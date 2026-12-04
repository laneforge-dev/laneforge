import { cn } from "@/lib/utils";
import type { SessionTone } from "../features/agents/sessionState";

interface StatusDotProps {
  tone: SessionTone;
  compact?: boolean;
  className?: string;
}

const toneClasses: Record<SessionTone, string> = {
  live: "bg-good shadow-[0_0_0_4px_var(--good-soft)]",
  waiting: "bg-brand shadow-[0_0_0_4px_var(--accent-soft)]",
  idle: "bg-muted-foreground shadow-[0_0_0_4px_var(--surface-soft)]",
  observed: "bg-transparent shadow-[inset_0_0_0_2px_var(--info)]",
  failed: "bg-warn shadow-[0_0_0_4px_var(--warn-soft)]"
};

export function StatusDot({ tone, compact = false, className }: StatusDotProps) {
  return (
    <i
      aria-hidden="true"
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
