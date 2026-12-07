import { ChevronRight } from "lucide-react";
import { useId, useState, type ReactNode } from "react";
import { cn } from "@/lib/utils";

interface DisclosureProps {
  summary: ReactNode;
  children: ReactNode;
  tone?: "normal" | "error";
  defaultOpen?: boolean;
}

export function Disclosure({ summary, children, tone = "normal", defaultOpen = false }: DisclosureProps) {
  const [choice, setChoice] = useState<boolean | null>(null);
  const open = choice ?? defaultOpen;
  const contentId = useId();
  return (
    <div
      className={cn(
        "w-[min(82%,1000px)] min-w-0 rounded-sm border border-line bg-surface max-[780px]:w-[92%]",
        tone === "error" && "border-warn"
      )}
    >
      <button
        type="button"
        aria-expanded={open}
        aria-controls={contentId}
        onClick={() => setChoice(!open)}
        className="flex min-h-11 w-full min-w-0 cursor-pointer items-center gap-2 bg-transparent px-3 py-2 text-left"
      >
        <ChevronRight
          className={cn("size-4 flex-none text-muted-foreground transition-[rotate] duration-150", open && "rotate-90")}
          strokeWidth={1.8}
          aria-hidden="true"
        />
        {summary}
      </button>
      {open && (
        <div id={contentId} className="selectable px-3 pb-3">
          {children}
        </div>
      )}
    </div>
  );
}
