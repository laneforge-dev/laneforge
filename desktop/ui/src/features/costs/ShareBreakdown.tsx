import { formatCost } from "../../lib/format";
import type { ShareRow } from "./costView";

interface ShareBreakdownProps {
  title: string;
  rows: ShareRow[];
  mono?: boolean;
}

export function ShareBreakdown({ title, rows, mono = false }: ShareBreakdownProps) {
  return (
    <section aria-label={title} className="grid min-w-0 content-start gap-3 rounded-[var(--r-md)] border border-line bg-surface p-4">
      <h3 className="text-xs font-medium text-muted-foreground">{title}</h3>
      {rows.length === 0 ? (
        <p className="text-xs text-muted-foreground">No spend in this period.</p>
      ) : (
        <div className="grid gap-3">
          {rows.slice(0, 6).map((row) => (
            <div key={row.name} className="grid grid-cols-[minmax(0,1fr)_auto_4ch] items-baseline gap-x-3 gap-y-1 text-xs">
              <span className={mono ? "truncate font-mono" : "truncate"}>{row.name}</span>
              <strong className="font-mono">{formatCost(row.costUsd)}</strong>
              <small className="text-right text-muted-foreground">{row.share}%</small>
              <div className="col-span-full h-1 overflow-hidden rounded-[9px] bg-soft" aria-hidden="true">
                <i className="block h-full rounded-[inherit] bg-brand" style={{ width: `${row.share}%` }} />
              </div>
            </div>
          ))}
        </div>
      )}
    </section>
  );
}
