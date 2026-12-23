import NumberFlow from "@number-flow/react";
import type { UsageLimitWindow } from "../../api/types/usageLimits";
import { Progress } from "@/components/ui/progress";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import { isWindowCurrent } from "../../domain/usageLimits/effectiveUsageLimits";
import {
  formatResetAbsolute,
  isAllowanceWindow,
  formatResetRelative,
  severityBarClass,
  severityFor,
  severityTextClass,
  usedPercent,
  windowScope
} from "../../domain/usageLimits/usageLimitFormat";

interface UsageLimitWindowRowProps {
  window: UsageLimitWindow;
  now: number;
}

export function UsageLimitWindowRow({ window, now }: UsageLimitWindowRowProps) {
  const used = usedPercent(window);
  const current = isWindowCurrent(window);
  const reset = window.status === "Reset";
  const severity = current ? severityFor(used) : "neutral";
  const allowance = isAllowanceWindow(window);
  const scope = windowScope(window);

  return (
    <div
      role="group"
      aria-label={window.label}
      data-severity={severity}
      data-status={window.status ?? "Current"}
      className="grid gap-1.5 py-1.5 first:pt-0 last:pb-0"
    >
      <div className="flex items-baseline justify-between gap-3">
        <span className="min-w-0 truncate">{window.label}</span>
        <span className={cn("flex-none font-mono tabular-nums", current ? severityTextClass[severity] : "text-muted-foreground")}>
          <span aria-hidden="true">
            <NumberFlow value={used} suffix={t(allowance ? "usageLimits.usedOfLimitSuffix" : "usageLimits.usedSuffix")} />
          </span>
          <span className="sr-only">{t(allowance ? "usageLimits.usedOfLimit" : "usageLimits.used", { percent: used })}</span>
        </span>
      </div>
      <Progress
        value={used}
        aria-label={t("usageLimits.windowUsed", { label: window.label })}
        className={cn(!current && "opacity-50")}
        indicatorClassName={current ? severityBarClass[severity] : "bg-muted-foreground"}
      />
      {scope && <span className="text-[11px] text-muted-foreground">{t("usageLimits.scope", { scope })}</span>}
      {reset && <span className="text-[11px] text-muted-foreground">{t("usageLimits.resetRefreshing")}</span>}
      {!reset && (window.resetsAt || !allowance) && (
        <span className="text-[11px] text-muted-foreground">
          {window.resetsAt ? (
            <>
              {formatResetRelative(window.resetsAt, now)} · <time dateTime={window.resetsAt}>{formatResetAbsolute(window.resetsAt)}</time>
            </>
          ) : (
            t("usageLimits.reset.unknown")
          )}
        </span>
      )}
    </div>
  );
}
