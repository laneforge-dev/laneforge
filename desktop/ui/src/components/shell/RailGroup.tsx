import { ChevronRight } from "lucide-react";
import { useId, type ReactNode } from "react";
import { cn } from "@/lib/utils";

interface RailGroupProps {
  label: string;
  expanded: boolean;
  onToggle: () => void;
  hideOnCompact?: boolean;
  children: ReactNode;
}

export function RailGroup({ label, expanded, onToggle, hideOnCompact = false, children }: RailGroupProps) {
  const id = useId();
  return (
    <section
      data-sidebar-group=""
      className={cn(
        "mt-2.5 grid w-full min-w-0 max-w-full gap-0.5 max-[720px]:mt-1.5 max-[720px]:border-t max-[720px]:border-line max-[720px]:pt-1.5",
        hideOnCompact && "max-[720px]:hidden"
      )}
    >
      <button
        type="button"
        data-sidebar-row=""
        data-sidebar-item=""
        aria-expanded={expanded}
        aria-controls={id}
        aria-label={`${label} section`}
        onClick={onToggle}
        className="flex min-h-7 w-full cursor-pointer items-center justify-between gap-2 rounded-[7px] px-2 text-[10px] font-bold tracking-[.12em] text-muted-foreground uppercase hover:text-text max-[720px]:hidden"
      >
        {label}
        <ChevronRight
          className={cn("size-3.5 transition-[rotate] duration-150", expanded && "rotate-90")}
          strokeWidth={1.8}
          aria-hidden="true"
        />
      </button>
      <div id={id} role="group" aria-label={label} className={cn("grid w-full min-w-0 max-w-full gap-0.5", !expanded && "hidden max-[720px]:grid")}>
        {children}
      </div>
    </section>
  );
}
