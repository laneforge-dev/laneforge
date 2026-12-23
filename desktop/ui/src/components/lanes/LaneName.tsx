import type { ElementType, HTMLAttributes } from "react";
import { GitBranch } from "lucide-react";
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip";
import { cn } from "@/lib/utils";

interface LaneNameProps extends HTMLAttributes<HTMLElement> {
  name: string;
  branch: string | null | undefined;
  as?: ElementType;
  side?: "top" | "right" | "bottom" | "left";
}

export function LaneName({ name, branch, as: Element = "span", className, side = "top", ...props }: LaneNameProps) {
  if (!branch || branch === name) {
    return (
      <Element data-lane-name="" {...props} className={cn("min-w-0 truncate", className)}>
        {name}
      </Element>
    );
  }

  return (
    <Tooltip>
      <TooltipTrigger asChild>
        <Element data-lane-name="" data-branch={branch} {...props} className={cn("min-w-0 truncate", className)}>
          {name}
        </Element>
      </TooltipTrigger>
      <TooltipContent side={side} className="flex max-w-[min(560px,90vw)] items-center gap-1.5">
        <GitBranch className="size-3.5 flex-none" aria-hidden="true" />
        <span className="font-mono [overflow-wrap:anywhere]">{branch}</span>
      </TooltipContent>
    </Tooltip>
  );
}
