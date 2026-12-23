import { useLayoutEffect, useRef, useState } from "react";
import { Button } from "@/components/ui/button";
import { CodeBlock } from "@/components/Code";
import { AnimatedValue } from "@/components/motion";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";

interface ChatCodeBlockProps {
  text: string;
  label?: string;
  className?: string;
}

export function ChatCodeBlock({ text, label, className }: ChatCodeBlockProps) {
  const block = useRef<HTMLPreElement>(null);
  const [expanded, setExpanded] = useState(false);
  const [overflowing, setOverflowing] = useState(false);

  useLayoutEffect(() => {
    const element = block.current;
    if (element && !expanded) {
      setOverflowing(element.scrollHeight > element.clientHeight + 1);
    }
  }, [text, expanded]);

  return (
    <div className="grid min-w-0 justify-items-start gap-1">
      <CodeBlock ref={block} aria-label={label} className={cn("w-full [word-break:break-word]", expanded ? "max-h-none" : "max-h-48 overflow-hidden", className)}>
        {text}
      </CodeBlock>
      {(overflowing || expanded) && (
        <Button
          variant="ghost"
          size="xs"
          aria-expanded={expanded}
          onClick={() => setExpanded((current) => !current)}
          className="min-h-0 px-1.5 py-0.5 text-xs font-normal text-muted-foreground hover:bg-raised hover:text-text hover:shadow-none"
        >
          <AnimatedValue value={expanded}>{t(expanded ? "agent.timeline.code.showLess" : "agent.timeline.code.showMore")}</AnimatedValue>
        </Button>
      )}
    </div>
  );
}
