import type { ReactNode } from "react";
import { cn } from "@/lib/utils";

export type RiskLevel = "high" | "low" | "clear";

interface RiskTagProps {
  level: RiskLevel;
  className?: string;
  children: ReactNode;
}

const levelClasses: Record<RiskLevel, string> = {
  high: "bg-warn-soft text-warn",
  low: "bg-brand-soft text-brand-ink",
  clear: "bg-good-soft text-good"
};

export function RiskTag({ level, className, children }: RiskTagProps) {
  return (
    <span
      className={cn(
        "inline-flex w-max items-center rounded-full px-2 py-0.5 text-[10px] font-bold tracking-[.06em] uppercase",
        levelClasses[level],
        className
      )}
    >
      {children}
    </span>
  );
}
