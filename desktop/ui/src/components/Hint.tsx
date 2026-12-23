import type { ReactElement, ReactNode } from "react";
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip";
import { KeyCombo } from "./keyboard/KeyCombo";

interface HintProps {
  label?: ReactNode;
  side?: "top" | "right" | "bottom" | "left";
  sideOffset?: number;
  keys?: string[];
  sequence?: boolean;
  children: ReactElement;
}

export function Hint({ label, side = "top", sideOffset, keys, sequence = false, children }: HintProps) {
  return (
    <Tooltip>
      <TooltipTrigger asChild>{children}</TooltipTrigger>
      {keys && keys.length > 0 ? (
        <TooltipContent side={side} sideOffset={sideOffset} className="flex items-center gap-2">
          {label}
          <KeyCombo keys={keys} sequence={sequence} className={sequence ? "tooltip-secondary" : undefined} />
        </TooltipContent>
      ) : (
        <TooltipContent side={side} sideOffset={sideOffset}>{label}</TooltipContent>
      )}
    </Tooltip>
  );
}
