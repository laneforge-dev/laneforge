import { useRef, type ReactNode } from "react";
import { cn } from "@/lib/utils";
import { useScrollMemory } from "../../router/useScrollMemory";

interface PageProps {
  className?: string;
  children: ReactNode;
}

export function Page({ className, children }: PageProps) {
  const scroller = useRef<HTMLDivElement>(null);
  useScrollMemory(scroller);
  return (
    <div ref={scroller} className="min-h-0 flex-1 overflow-y-auto">
      <div className={cn("w-full p-[clamp(20px,3vw,32px)] max-[720px]:px-3.5 max-[720px]:py-[18px]", className)}>
        {children}
      </div>
    </div>
  );
}
