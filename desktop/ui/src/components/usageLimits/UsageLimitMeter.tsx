import type { UsageLimitWindow } from "../../api/types/usageLimits";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import { isWindowCurrent } from "../../domain/usageLimits/effectiveUsageLimits";
import { compactLabel, severityFor, severityTextClass, usedPercent } from "../../domain/usageLimits/usageLimitFormat";

interface UsageLimitMeterProps {
  window: UsageLimitWindow;
}

function shortLabel(window: UsageLimitWindow): string {
  return window.kind === "Weekly" ? t("usageLimits.compact.weekShort") : compactLabel(window);
}

export function UsageLimitMeter({ window }: UsageLimitMeterProps) {
  const used = usedPercent(window);
  const current = isWindowCurrent(window);
  const severity = current ? severityFor(used) : "neutral";

  return (
    <span data-severity={severity} data-status={window.status ?? "Current"}>
      <span className="text-muted-foreground">{shortLabel(window)}</span>{" "}
      <span className={cn("tabular-nums", current ? severityTextClass[severity] : "text-muted-foreground")}>{used}%</span>
    </span>
  );
}
