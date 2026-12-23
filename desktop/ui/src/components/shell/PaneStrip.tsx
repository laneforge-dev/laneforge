import type { ComponentProps, ReactNode } from "react";
import { Button } from "@/components/ui/button";
import { Hint } from "@/components/Hint";
import { cn } from "@/lib/utils";
import { handleSidebarKeyDown } from "./sidebarKeyboard";

interface PaneStripProps {
  label: string;
  children: ReactNode;
  footer?: ReactNode;
}

export function PaneStrip({ label, children, footer }: PaneStripProps) {
  return (
    <div role="group" aria-label={label} data-slot="pane-strip" onKeyDown={handleSidebarKeyDown} className="flex h-full min-h-0 flex-col">
      <div className="grid min-h-0 w-full flex-1 content-start justify-items-center gap-1 overflow-x-hidden overflow-y-auto px-1 py-2.5">{children}</div>
      {footer && <div className="grid w-full flex-none justify-items-center gap-1 border-t border-divider px-1 py-2">{footer}</div>}
    </div>
  );
}

export function PaneStripSeparator() {
  return <span aria-hidden="true" className="my-1 h-px w-6 bg-divider" />;
}

interface PaneStripButtonProps extends Omit<ComponentProps<"button">, "children"> {
  label: string;
  hint?: string;
  keys?: string[];
  icon: ReactNode;
  current?: "page" | "true";
  selected?: boolean;
  badge?: boolean;
}

export function PaneStripButton({ label, hint, keys, icon, current, selected = false, badge = false, className, ...props }: PaneStripButtonProps) {
  return (
    <Hint label={hint ?? label} keys={keys} side="right">
      <Button
        type="button"
        variant="ghost"
        aria-label={label}
        aria-current={current}
        data-pane-strip-item=""
        data-sidebar-item=""
        className={cn(
          "relative size-9 min-h-9 flex-none rounded-lg p-0 hover:bg-raised hover:shadow-none [&_svg]:size-[18px]",
          (current || selected) && "bg-raised text-text",
          current && "before:absolute before:-left-1 before:h-[18px] before:w-[3px] before:rounded-r-[3px] before:bg-brand",
          className
        )}
        {...props}
      >
        {icon}
        {badge && <span aria-hidden="true" data-slot="strip-badge" className="absolute top-1 right-1 size-2 rounded-full bg-text ring-2 ring-[var(--pane-bg)]" />}
      </Button>
    </Hint>
  );
}
