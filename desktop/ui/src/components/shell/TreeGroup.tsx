import { ChevronRight, Plus } from "lucide-react";
import type { ReactNode } from "react";
import { Button } from "@/components/ui/button";
import { CollapsibleContent } from "@/components/ui/collapsible";
import { AnimatedValue, CollapseRoot, CollapseTrigger, useInSlidingIndicatorScope } from "@/components/motion";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import { Hint } from "../Hint";
import { RailItemMenu, type RailMenuItem } from "./RailItemMenu";
import { navActiveProps, shellItemClass } from "./shellItem";

interface TreeGroupProps {
  label: string;
  revealId?: string;
  count: number;
  countDescription: string;
  countHint?: string;
  highlighted?: boolean;
  expanded: boolean;
  onToggle: () => void;
  active?: boolean;
  onSelect?: () => void;
  menuItems?: RailMenuItem[];
  addLabel?: string;
  countWhileCollapsed?: boolean;
  onAdd?: () => void;
  flipKey?: string;
  children: ReactNode;
}

const countHintOffset = 36;

const headerClass = cn(shellItemClass, "min-h-7 rounded-md text-xs");

export function TreeGroup({
  label,
  revealId,
  count,
  countDescription,
  countHint,
  highlighted = false,
  expanded,
  onToggle,
  active = false,
  onSelect,
  menuItems = [],
  addLabel,
  onAdd,
  countWhileCollapsed = false,
  flipKey,
  children
}: TreeGroupProps) {
  const sliding = useInSlidingIndicatorScope();
  const badge = (
    <span data-tree-count="" className={cn("text-[11px] tabular-nums", highlighted && "font-bold text-text", countWhileCollapsed && expanded && "sr-only")}>
      <AnimatedValue value={count}>{count}</AnimatedValue>
      <span className={countWhileCollapsed && !expanded ? undefined : "sr-only"}> {countDescription}</span>
    </span>
  );
  const countBadge = countHint && !(countWhileCollapsed && expanded) ? (
    <Hint label={countHint} side="right" sideOffset={countHintOffset}>
      {badge}
    </Hint>
  ) : (
    badge
  );
  const chevron = (
    <ChevronRight
      className="size-3.5 transition-transform duration-base group-data-[state=open]/tree:rotate-90"
      strokeWidth={1.8}
      aria-hidden="true"
    />
  );

  return (
    <CollapseRoot open={expanded} onOpenChange={() => onToggle()} asChild>
      <div data-sidebar-group="" data-tree-group={revealId} className="group/tree grid w-full min-w-0 max-w-full gap-0.5">
        <div data-sidebar-row="" data-flip-key={flipKey} className="w-full min-w-0">
          <RailItemMenu label={label} items={menuItems}>
            {onSelect ? (
              <div
                {...navActiveProps(active)}
                className={cn(
                  "group/row relative grid w-full items-center rounded-md transition-colors hover:bg-raised",
                  onAdd && addLabel ? "grid-cols-[minmax(0,1fr)_24px_24px]" : "grid-cols-[minmax(0,1fr)_24px]",
                  active && !sliding && "bg-raised"
                )}
              >
                <Button
                  type="button"
                  variant="ghost"
                  size="xs"
                  data-sidebar-item=""
                  aria-current={active ? "page" : undefined}
                  onClick={onSelect}
                  className={cn(headerClass, "grid grid-cols-[minmax(0,1fr)_auto] items-center gap-1.5 rounded-r-none pl-[9px] text-left hover:bg-transparent", active && "text-text")}
                >
                  <span className="truncate">{label}</span>
                  {countBadge}
                </Button>
                {onAdd && addLabel && (
                  <Hint label={addLabel} side="right">
                    <Button
                      type="button"
                      variant="ghost"
                      size="icon-xs"
                      aria-label={addLabel}
                      onClick={onAdd}
                      className="grid size-6 min-h-6 place-items-center self-center justify-self-center rounded-md p-0 text-muted-foreground hover:bg-soft hover:text-text"
                    >
                      <Plus className="size-3.5" strokeWidth={1.8} aria-hidden="true" />
                    </Button>
                  </Hint>
                )}
                <CollapseTrigger asChild>
                  <Button
                    type="button"
                    variant="ghost"
                    size="icon-xs"
                    tabIndex={-1}
                    aria-label={t(expanded ? "tree.collapse" : "tree.expand", { label })}
                    className={cn(headerClass, "grid h-7 w-6 place-items-center rounded-l-none p-0 hover:bg-transparent hover:text-text")}
                  >
                    {chevron}
                  </Button>
                </CollapseTrigger>
              </div>
            ) : (
              <CollapseTrigger asChild>
                <Button
                  type="button"
                  variant="ghost"
                  size="xs"
                  data-sidebar-item=""
                  className={cn(headerClass, "grid grid-cols-[minmax(0,1fr)_auto_14px] items-center gap-1.5 px-[9px] text-left")}
                >
                  <span className="truncate">{label}</span>
                  {countBadge}
                  {chevron}
                </Button>
              </CollapseTrigger>
            )}
          </RailItemMenu>
        </div>
        <CollapsibleContent
          role="group"
          aria-label={label}
          className="mt-0.5 mb-1 ml-[13px] grid w-[calc(100%_-_13px)] min-w-0 max-w-[calc(100%_-_13px)] gap-0.5 border-l border-divider pl-1.5"
        >
          {children}
        </CollapsibleContent>
      </div>
    </CollapseRoot>
  );
}
