import { ChevronRight } from "lucide-react";
import { useId, type ReactNode } from "react";
import { cn } from "@/lib/utils";
import { RailItemMenu, type RailMenuItem } from "./RailItemMenu";

interface TreeGroupProps {
  label: string;
  count: number;
  countDescription: string;
  highlighted?: boolean;
  expanded: boolean;
  onToggle: () => void;
  active?: boolean;
  onSelect?: () => void;
  menuItems?: RailMenuItem[];
  children: ReactNode;
}

const headerClass =
  "min-h-7 cursor-pointer rounded-[7px] text-left text-xs text-muted-foreground hover:bg-raised hover:text-text";

export function TreeGroup({
  label,
  count,
  countDescription,
  highlighted = false,
  expanded,
  onToggle,
  active = false,
  onSelect,
  menuItems = [],
  children
}: TreeGroupProps) {
  const id = useId();
  const countBadge = (
    <span className={cn("text-[11px] tabular-nums", highlighted && "font-bold text-brand-ink")}>
      {count}
      <span className="sr-only"> {countDescription}</span>
    </span>
  );
  const chevron = (
    <ChevronRight className={cn("size-3.5 transition-[rotate] duration-150", expanded && "rotate-90")} strokeWidth={1.8} aria-hidden="true" />
  );

  return (
    <div data-sidebar-group="" className="grid w-full min-w-0 max-w-full gap-0.5">
      <div data-sidebar-row="" className="w-full min-w-0">
        <RailItemMenu label={label} items={menuItems}>
          {onSelect ? (
            <div
              className={cn(
                "relative grid w-full grid-cols-[minmax(0,1fr)_24px] items-center rounded-[7px]",
                active && "bg-raised before:absolute before:-left-2.5 before:h-4 before:w-[3px] before:rounded-r-[3px] before:bg-brand"
              )}
            >
              <button
                type="button"
                data-sidebar-item=""
                aria-current={active ? "page" : undefined}
                onClick={onSelect}
                className={cn(headerClass, "grid w-full grid-cols-[minmax(0,1fr)_auto] items-center gap-1.5 pl-[9px]", active && "text-text")}
              >
                <span className="truncate">{label}</span>
                {countBadge}
              </button>
              <button
                type="button"
                tabIndex={-1}
                aria-expanded={expanded}
                aria-controls={id}
                aria-label={`${expanded ? "Collapse" : "Expand"} ${label}`}
                onClick={onToggle}
                className={cn(headerClass, "grid h-7 w-6 place-items-center")}
              >
                {chevron}
              </button>
            </div>
          ) : (
            <button
              type="button"
              data-sidebar-item=""
              aria-expanded={expanded}
              aria-controls={id}
              onClick={onToggle}
              className={cn(headerClass, "grid w-full grid-cols-[minmax(0,1fr)_auto_14px] items-center gap-1.5 px-[9px]")}
            >
              <span className="truncate">{label}</span>
              {countBadge}
              {chevron}
            </button>
          )}
        </RailItemMenu>
      </div>
      {expanded && (
        <div
          id={id}
          role="group"
          aria-label={label}
          className="mt-0.5 mb-1 ml-[13px] grid w-[calc(100%_-_13px)] min-w-0 max-w-[calc(100%_-_13px)] gap-0.5 border-l border-line pl-1.5"
        >
          {children}
        </div>
      )}
    </div>
  );
}
