import type { UsageLimitWindow } from "../../api/types/usageLimits";
import { Progress } from "@/components/ui/progress";
import { cn } from "@/lib/utils";
import { compactLabel, severityBarClass, severityFor, severityTextClass, usedPercent } from "./usageLimitFormat";

interface UsageLimitMeterProps {
  window: UsageLimitWindow;
}

export function UsageLimitMeter({ window }: UsageLimitMeterProps) {
  const used = usedPercent(window);
  const severity = severityFor(used);

  return (
    <span data-severity={severity} className="inline-flex items-center gap-1.5">
      <span className="text-muted-foreground">{compactLabel(window)}</span>
      <Progress value={used} aria-hidden="true" className="h-1 w-10" indicatorClassName={severityBarClass[severity]} />
      <span className={cn("tabular-nums", severityTextClass[severity])}>{used}%</span>
    </span>
  );
}
