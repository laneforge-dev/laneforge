import type { ReactNode } from "react";
import { cn } from "@/lib/utils";

export interface Kpi {
  label: string;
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
    <section
      aria-label={label}
      className={cn(
        "grid gap-px overflow-hidden rounded-[var(--r-md)] border border-line bg-line max-[780px]:grid-cols-2",
        items.length === 5 ? "grid-cols-5 max-[780px]:[&>:first-child]:col-span-full" : items.length === 3 ? "grid-cols-3 max-[780px]:grid-cols-1" : "grid-cols-4"
      )}
    >
      {items.map((item) => (
        <div key={item.label} role="group" aria-label={item.label} className="grid min-w-0 content-start gap-1 bg-surface p-4">
          <small className="text-[11px] text-muted-foreground">{item.label}</small>
          <strong className={cn("font-mono text-2xl tracking-[-.03em] tabular-nums max-[780px]:text-xl", item.valueClassName)}>
            {item.value}
          </strong>
          {item.detail && <span className="text-xs text-muted-foreground">{item.detail}</span>}
          {item.progress !== undefined && (
            <div className="mt-1 h-1.5 overflow-hidden rounded-[9px] bg-soft" aria-hidden="true">
              <i className="block h-full rounded-[inherit] bg-good" style={{ width: `${Math.min(100, Math.max(0, item.progress))}%` }} />
            </div>
          )}
        </div>
      ))}
    </section>
  );
}
