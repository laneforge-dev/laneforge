import type { ReactNode } from "react";
import { AnimatedValue } from "@/components/motion";
import { Progress } from "@/components/ui/progress";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import { Hint } from "./Hint";

export interface Kpi {
  label: string;
  hint?: string;
  value: ReactNode;
  detail?: ReactNode;
  valueClassName?: string;
  progress?: number;
}

interface KpiStripProps {
  label: string;
  items: Kpi[];
}

export function KpiStrip({ label, items }: KpiStripProps) {
  return (
    <div
      role="group"
      aria-label={label}
      className={cn(
        "grid gap-px overflow-hidden rounded-[var(--r-md)] bg-text/10 max-[780px]:grid-cols-2",
        items.length === 5 ? "grid-cols-5 max-[780px]:[&>:first-child]:col-span-full" : items.length === 3 ? "grid-cols-3 max-[780px]:grid-cols-1" : "grid-cols-4"
      )}
    >
      {items.map((item) => (
        <div key={item.label} role="group" aria-label={item.label} className="grid min-w-0 content-start gap-1 bg-surface p-4">
          {item.hint ? (
            <Hint label={item.hint}>
              <small data-kpi-hint="" className="w-fit cursor-help text-[11px] text-muted-foreground underline decoration-dotted underline-offset-2">
                {item.label}
              </small>
            </Hint>
          ) : (
            <small className="text-[11px] text-muted-foreground">{item.label}</small>
          )}
          <strong className={cn("text-2xl tracking-[-.03em] tabular-nums max-[780px]:text-xl", item.valueClassName)}>
            <AnimatedValue value={typeof item.value === "string" || typeof item.value === "number" ? item.value : undefined}>{item.value}</AnimatedValue>
          </strong>
          {item.detail && <span className="text-xs text-muted-foreground">{item.detail}</span>}
          {item.progress !== undefined && (
            <Progress
              value={Math.min(100, Math.max(0, item.progress))}
              aria-label={t("kpi.progress", { label: item.label })}
              className="mt-1 h-1.5"
              indicatorClassName="bg-good"
            />
          )}
        </div>
      ))}
    </div>
  );
}
