import type { ReactNode } from "react";
import { cn } from "@/lib/utils";
import { Hint } from "../Hint";
import { RailItemMenu, type RailMenuItem } from "./RailItemMenu";

interface TreeRowProps {
  label: string;
  leading?: ReactNode;
  trailing?: ReactNode;
  active: boolean;
  muted?: boolean;
  menuItems?: RailMenuItem[];
  onSelect: () => void;
}

export function TreeRow({ label, leading, trailing, active, muted = false, menuItems = [], onSelect }: TreeRowProps) {
  return (
    <div data-sidebar-row="" className="w-full min-w-0">
      <RailItemMenu label={label} items={menuItems}>
        <Hint label={label} side="right">
          <button
            type="button"
            data-sidebar-item=""
            aria-current={active ? "page" : undefined}
            onClick={onSelect}
            className={cn(
              "relative flex min-h-7 w-full min-w-0 max-w-full cursor-pointer items-center gap-[9px] rounded-[7px] px-2 text-left text-xs text-muted-foreground hover:bg-raised hover:text-text",
              muted && "text-faint",
              active &&
                "bg-raised text-text before:absolute before:-left-[30px] before:h-4 before:w-[3px] before:rounded-r-[3px] before:bg-brand"
            )}
          >
            {leading}
            <span className="min-w-0 flex-1 truncate">{label}</span>
            {trailing}
          </button>
        </Hint>
      </RailItemMenu>
    </div>
  );
}
