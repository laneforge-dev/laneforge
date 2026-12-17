import { ChevronRight } from "lucide-react";
import type { ReactNode } from "react";
import { cn } from "@/lib/utils";

interface RepoGroupToggleProps {
  name: string;
  meta?: ReactNode;
  expanded: boolean;
  controls?: string;
  onToggle: () => void;
  band?: boolean;
  children?: ReactNode;
}

export function RepoGroupToggle({ name, meta, expanded, controls, onToggle, band = false, children }: RepoGroupToggleProps) {
  return (
    <button
      type="button"
      aria-expanded={expanded}
      aria-controls={controls}
      onClick={onToggle}
      className={cn(
        "flex min-h-8 max-w-full cursor-pointer items-center justify-start gap-2 rounded-sm border border-transparent bg-transparent pr-3 pl-2 text-text hover:bg-raised",
        band ? "min-h-10 w-full rounded-none bg-raised px-3" : "w-max"
      )}
    >
      <ChevronRight
        className={cn("size-4 flex-none text-muted-foreground transition-[rotate] duration-150", expanded && "rotate-90")}
        strokeWidth={1.8}
        aria-hidden="true"
      />
      <strong className="min-w-0 truncate text-sm" title={name}>{name}</strong>
      {meta && <small className="ml-1 flex-none text-xs text-muted-foreground">{meta}</small>}
      {children}
    </button>
  );
}
