import { formatCost } from "../../lib/format";

export interface TrendBar {
  label: string;
  costUsd: number;
}

interface TrendCardProps {
  title: string;
  bars: TrendBar[];
}

function axisLabels(bars: TrendBar[]): string[] {
  if (bars.length <= 8) {
    return bars.map((bar) => bar.label);
  }

  const step = Math.ceil((bars.length - 1) / 4);
  return bars.filter((_, index) => index % step === 0 || index === bars.length - 1).map((bar) => bar.label);
}

export function TrendCard({ title, bars }: TrendCardProps) {
  const peak = Math.max(0, ...bars.map((bar) => bar.costUsd));
  const average = bars.length > 0 ? bars.reduce((sum, bar) => sum + bar.costUsd, 0) / bars.length : 0;

  return (
    <section aria-label={title} className="rounded-[var(--r-md)] border border-line bg-surface p-4">
      <div className="flex flex-wrap items-baseline justify-between gap-2">
        <h3>{title}</h3>
        <small className="text-muted-foreground">
          Peak {formatCost(peak)} · average {formatCost(average)}
        </small>
      </div>
      <div className="relative mt-5 flex h-[150px] items-end gap-2 max-[780px]:gap-[3px]">
        {bars.map((bar) => (
          <i
            key={bar.label}
            title={`${bar.label} · ${formatCost(bar.costUsd)}`}
            className="group relative min-h-1 flex-1 rounded-[4px_4px_1px_1px] bg-[color-mix(in_srgb,var(--accent)_64%,var(--surface))] hover:bg-brand"
            style={{ height: `${peak > 0 ? (bar.costUsd / peak) * 100 : 0}%` }}
          >
            <b className="pointer-events-none absolute bottom-[calc(100%+4px)] left-1/2 -translate-x-1/2 rounded-[5px] bg-soft px-2 py-0.5 text-[11px] font-medium whitespace-nowrap text-text opacity-0 group-hover:opacity-100">
              {formatCost(bar.costUsd)}
            </b>
          </i>
        ))}
        {peak > 0 && (
          <span
            aria-hidden="true"
            className="pointer-events-none absolute inset-x-0 border-t border-dashed border-[color-mix(in_srgb,var(--text)_45%,transparent)]"
            style={{ bottom: `${(average / peak) * 100}%` }}
          />
        )}
      </div>
      <div className="mt-2 flex justify-between text-muted-foreground">
        {axisLabels(bars).map((label) => (
          <small key={label}>{label}</small>
        ))}
      </div>
    </section>
  );
}
