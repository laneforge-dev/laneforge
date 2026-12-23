import { useRef, useState, type ElementType, type ReactNode } from "react";
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip";
import { cn } from "@/lib/utils";

interface TruncatedTextProps {
  text: string;
  children?: ReactNode;
  as?: ElementType;
  className?: string;
  id?: string;
  side?: "top" | "right" | "bottom" | "left";
}

function isTruncated(element: HTMLElement | null): boolean {
  return element !== null && (element.scrollWidth > element.clientWidth || element.scrollHeight > element.clientHeight + 1);
}

export function TruncatedText({ text, children, as: Element = "span", className, id, side = "bottom" }: TruncatedTextProps) {
  const ref = useRef<HTMLElement>(null);
  const [open, setOpen] = useState(false);

  return (
    <Tooltip open={open} onOpenChange={(next) => setOpen(next && (isTruncated(ref.current) || (typeof children === "string" && children !== text)))}>
      <TooltipTrigger asChild>
        <Element ref={ref} id={id} data-full-text={text} className={cn("min-w-0 truncate", className)}>
          {children ?? text}
        </Element>
      </TooltipTrigger>
      <TooltipContent side={side} className="max-w-[min(560px,90vw)] [overflow-wrap:anywhere]">
        {text}
      </TooltipContent>
    </Tooltip>
  );
}
