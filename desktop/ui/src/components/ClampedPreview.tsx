import { useId, useLayoutEffect, useRef, useState, type ReactNode } from "react";
import { Collapsible, CollapsibleTrigger } from "@/components/ui/collapsible";
import { Separator } from "@/components/ui/separator";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";

interface ClampedPreviewProps {
  maxHeight: number;
  moreLabel: string;
  children: ReactNode;
  className?: string;
}

function snapToBlockEdge(container: HTMLElement, maxHeight: number) {
  let parent: Element = container;
  while (parent.children.length === 1) {
    parent = parent.children[0];
  }
  const top = container.getBoundingClientRect().top;
  for (const block of Array.from(parent.children)) {
    const rect = block.getBoundingClientRect();
    if (rect.bottom - top > maxHeight) {
      const edge = rect.top - top;
      return edge > 0 ? edge : maxHeight;
    }
  }
  return maxHeight;
}

export function ClampedPreview({ maxHeight, moreLabel, children, className }: ClampedPreviewProps) {
  const id = useId();
  const body = useRef<HTMLDivElement>(null);
  const [naturalHeight, setNaturalHeight] = useState(0);
  const [clampHeight, setClampHeight] = useState(maxHeight);
  const [expanded, setExpanded] = useState(false);
  const overflowing = naturalHeight > maxHeight + 1;

  useLayoutEffect(() => {
    const element = body.current;
    if (!element) {
      return;
    }

    const measure = () => {
      setNaturalHeight(element.scrollHeight);
      setClampHeight(snapToBlockEdge(element, maxHeight));
    };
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
    <Collapsible open={expanded} onOpenChange={setExpanded} className={cn("grid overflow-hidden rounded-sm bg-raised text-text", className)}>
      <div
        id={id}
        ref={body}
        data-clamped={clamped || undefined}
        style={overflowing ? { maxHeight: clamped ? clampHeight : naturalHeight } : undefined}
        className="min-w-0 overflow-hidden px-4 transition-[max-height] duration-base"
      >
        {children}
      </div>
      {overflowing && (
        <>
          <Separator />
          <CollapsibleTrigger aria-controls={id} className="px-4">
            {expanded ? t("common.showLess") : moreLabel}
          </CollapsibleTrigger>
        </>
      )}
    </Collapsible>
  );
}
