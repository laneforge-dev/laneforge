import type { LucideIcon } from "lucide-react";
import { cn } from "@/lib/utils";
import { Hint } from "../Hint";

interface RailLinkProps {
  label: string;
  icon: LucideIcon;
  active?: boolean;
  containsActive?: boolean;
  count?: number;
  shortcut?: string;
  onSelect: () => void;
}

export function RailLink({ label, icon: Icon, active = false, containsActive = false, count = 0, shortcut, onSelect }: RailLinkProps) {
  return (
    <Hint label={shortcut ? `${label} ${shortcut}` : label} side="right">
      <button
        type="button"
        data-sidebar-row=""
        data-sidebar-item=""
        aria-current={active ? "page" : undefined}
        onClick={onSelect}
        className={cn(
          "relative flex min-h-9 w-full cursor-pointer items-center gap-2.5 rounded-[9px] px-[9px] text-[13px] text-muted-foreground hover:bg-raised hover:text-text",
          "max-[720px]:size-11 max-[720px]:justify-center max-[720px]:p-0",
          (active || containsActive) && "text-text",
          active && "bg-raised",
          (active || containsActive) &&
            "before:absolute before:-left-2.5 before:h-[18px] before:w-[3px] before:rounded-r-[3px] max-[720px]:before:-left-1.5",
          active && "before:bg-brand",
          containsActive && "max-[720px]:bg-raised max-[720px]:before:bg-brand"
        )}
      >
        <Icon className="size-[18px] flex-none" strokeWidth={1.8} aria-hidden="true" />
        <span className="max-[720px]:sr-only">{label}</span>
        {count > 0 && (
          <span className="ml-auto text-[11px] font-bold text-brand-ink tabular-nums max-[720px]:sr-only">
            {count}
            <span className="sr-only"> waiting</span>
          </span>
        )}
      </button>
    </Hint>
  );
}
