import NumberFlow from "@number-flow/react";
import type { UsageLimitWindow } from "../../api/types/usageLimits";
import { Progress } from "@/components/ui/progress";
import { cn } from "@/lib/utils";
import {
  formatResetAbsolute,
  formatResetRelative,
  severityBarClass,
  severityFor,
  severityTextClass,
  usedPercent
} from "./usageLimitFormat";

interface UsageLimitWindowRowProps {
  window: UsageLimitWindow;
  now: number;
}

export function UsageLimitWindowRow({ window, now }: UsageLimitWindowRowProps) {
  const used = usedPercent(window);
  const severity = severityFor(used);

  return (
    <div role="group" aria-label={window.label} data-severity={severity} className="grid gap-1.5 border-b border-line py-3 first:pt-0 last:border-b-0 last:pb-0">
      <div className="flex items-baseline justify-between gap-3">
        <span className="min-w-0 truncate">{window.label}</span>
        <span className={cn("flex-none font-mono tabular-nums", severityTextClass[severity])}>
          <span aria-hidden="true">
            <NumberFlow value={used} suffix="% used" />
          </span>
          <span className="sr-only">{used}% used</span>
        </span>
      </div>
      <Progress value={used} aria-label={`${window.label} used`} indicatorClassName={severityBarClass[severity]} />
      <span className="text-[11px] text-muted-foreground">
        {window.resetsAt ? (
          <>
            {formatResetRelative(window.resetsAt, now)} · <time dateTime={window.resetsAt}>{formatResetAbsolute(window.resetsAt)}</time>
          </>
        ) : (
          "Reset time unknown"
        )}
      </span>
    </div>
  );
}
