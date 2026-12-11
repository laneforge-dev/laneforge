import { useId, useLayoutEffect, useRef, useState, type ReactNode } from "react";
import { cn } from "@/lib/utils";

interface ClampedPreviewProps {
  maxHeight: number;
  moreLabel: string;
  children: ReactNode;
  className?: string;
}

export function ClampedPreview({ maxHeight, moreLabel, children, className }: ClampedPreviewProps) {
  const id = useId();
  const body = useRef<HTMLDivElement>(null);
  const [overflowing, setOverflowing] = useState(false);
  const [expanded, setExpanded] = useState(false);

  useLayoutEffect(() => {
    const element = body.current;
    if (!element) {
      return;
    }

    const measure = () => setOverflowing(element.scrollHeight > maxHeight + 1);
    measure();
    if (typeof ResizeObserver === "undefined") {
      return;
    }

    const observer = new ResizeObserver(measure);
    observer.observe(element);
    return () => observer.disconnect();
  }, [maxHeight]);

  const clamped = overflowing && !expanded;
  return (
    <div className={cn("grid justify-items-start gap-1.5", className)}>
      <div
        id={id}
        ref={body}
        data-clamped={clamped || undefined}
        style={clamped ? { maxHeight } : undefined}
        className={cn(
          "w-full min-w-0 overflow-hidden rounded-[var(--r-md)] border border-line bg-raised px-4",
          clamped && "[mask-image:linear-gradient(to_bottom,black_calc(100%-32px),transparent)]"
        )}
      >
        {children}
      </div>
      {overflowing && (
        <button
          type="button"
          aria-expanded={expanded}
          aria-controls={id}
          onClick={() => setExpanded((current) => !current)}
          className="cursor-pointer text-xs text-muted-foreground hover:text-text"
        >
          {expanded ? "Show less" : moreLabel}
        </button>
      )}
    </div>
  );
}
