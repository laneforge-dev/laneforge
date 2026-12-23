import { useRef, useState, type ReactNode } from "react";
import { useInSlidingIndicatorScope } from "@/components/motion";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";
import {
  Tooltip,
  TooltipContent,
  TooltipTrigger,
} from "@/components/ui/tooltip";
import { RailItemMenu, type RailMenuItem } from "./RailItemMenu";
import { navActiveProps, shellItemClass } from "./shellItem";

interface TreeRowProps {
  label: string;
  hint?: string;
  detail?: string | null;
  leading?: ReactNode;
  trailing?: ReactNode;
  active: boolean;
  muted?: boolean;
  menuItems?: RailMenuItem[];
  flipKey?: string;
  onSelect: () => void;
}

export function TreeRow({
  label,
  hint,
  detail,
  leading,
  trailing,
  active,
  muted = false,
  menuItems = [],
  flipKey,
  onSelect,
}: TreeRowProps) {
  const row = useRef<HTMLButtonElement>(null);
  const sliding = useInSlidingIndicatorScope();
  const [hintOpen, setHintOpen] = useState(false);
  const showHintWhenTruncated = (open: boolean) => {
    const truncated = [...(row.current?.querySelectorAll<HTMLElement>(".truncate") ?? [])].some(
      (element) => element.scrollWidth > element.clientWidth,
    );
    setHintOpen(open && (truncated || Boolean(detail)));
  };

  return (
    <div data-sidebar-row="" data-flip-key={flipKey} className="w-full min-w-0">
      <RailItemMenu label={label} items={menuItems}>
        <Tooltip open={hintOpen} onOpenChange={showHintWhenTruncated}>
          <TooltipTrigger asChild>
            <Button
              type="button"
              variant="ghost"
              size="xs"
              ref={row}
              data-sidebar-item=""
              aria-current={active ? "page" : undefined}
              {...navActiveProps(active)}
              onClick={onSelect}
              className={cn(
                shellItemClass,
                "min-h-7 gap-[9px] rounded-md",
                muted && "italic",
                active && "text-text",
                active && !sliding && "bg-raised",
              )}
            >
              {leading}
              <span className="min-w-0 flex-1 truncate text-left">
                {label}
              </span>
              {trailing}
            </Button>
          </TooltipTrigger>
          <TooltipContent side="right" className={detail ? "grid gap-0.5" : undefined}>
            <span>{hint ?? label}</span>
            {detail && <span className="font-mono tooltip-secondary">{detail}</span>}
          </TooltipContent>
        </Tooltip>
      </RailItemMenu>
    </div>
  );
}
