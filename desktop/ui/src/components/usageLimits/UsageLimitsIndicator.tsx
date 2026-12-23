import { Fragment } from "react";
import { useAgentLabel } from "../../domain/agentCatalog/agentCatalogStore";
import { Button } from "@/components/ui/button";
import { DisplayText, t } from "@/i18n";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { effectiveSnapshot, isLimitReachedNow, nextResetAt } from "../../domain/usageLimits/effectiveUsageLimits";
import { compactWindows, freshnessLabel, severityTextClass, updatedLabel, usageSummary } from "../../domain/usageLimits/usageLimitFormat";
import { snapshotFor, useUsageLimits } from "../../domain/usageLimits/usageLimitsStore";
import { UsageLimitMeter } from "./UsageLimitMeter";
import { UsageLimitWindowRow } from "./UsageLimitWindowRow";
import { useClock } from "./useClock";

interface UsageLimitsIndicatorProps {
  agentId: string;
}

export function UsageLimitsIndicator({ agentId }: UsageLimitsIndicatorProps) {
  const agentLabel = useAgentLabel();
  const state = useUsageLimits();
  const raw = snapshotFor(state, agentId);
  const now = useClock(raw ? nextResetAt([raw], Date.now()) : null);
  const snapshot = raw ? effectiveSnapshot(raw, now) : null;
  const freshness = snapshot ? freshnessLabel(snapshot) : "";
  const windows = snapshot ? compactWindows(snapshot) : [];
  const available = snapshot !== null && windows.length > 0;
  const label = available ? usageSummary(snapshot, now) : t("usageLimits.notAvailable", { agent: agentLabel(agentId) });

  return (
    <Popover>
      <PopoverTrigger asChild>
        <Button
          type="button"
          variant="ghost"
          size="sm"
          data-testid="usage-limits-indicator"
          className="gap-1.5 px-1.5 font-mono text-[11px]"
        >
          {available ? (
            <>
              {isLimitReachedNow(snapshot) && <span className={severityTextClass.danger}>{t("usageLimits.limitReached")}</span>}
              <span data-usage-windows="" className="whitespace-nowrap">
                {windows.map((window, index) => (
                  <Fragment key={window.id}>
                    {index > 0 && <span className="text-faint">{" · "}</span>}
                    <UsageLimitMeter window={window} />
                  </Fragment>
                ))}
              </span>
              {freshness && <span data-testid="usage-limits-freshness" className="text-muted-foreground">{freshness}</span>}
            </>
          ) : (
            <span className="text-muted-foreground">{t("usageLimits.na")}</span>
          )}
          <span className="sr-only">{`, ${t("usageLimits.open", { label })}`}</span>
        </Button>
      </PopoverTrigger>
      <PopoverContent
        side="top"
        align="end"
        sideOffset={8}
        aria-label={t("usageLimits.title", { agent: agentLabel(agentId) })}
        className="grid w-72 max-w-[calc(100vw-24px)] gap-2.5 rounded-lg p-3 text-left text-[12px] font-normal text-text"
      >
        <div className="grid gap-0.5">
          <strong>{t("usageLimits.title", { agent: agentLabel(agentId) })}</strong>
          <span className="text-[11px] text-muted-foreground">{t("usageLimits.accountWide")}</span>
        </div>
        {snapshot && snapshot.windows.length > 0 && (
          <div>
            {snapshot.windows.map((window) => (
              <UsageLimitWindowRow key={window.id} window={window} now={now} />
            ))}
          </div>
        )}
        {snapshot?.message && <span className="text-muted-foreground">
            <DisplayText value={snapshot.message} />
          </span>}
        {!snapshot && <span className="text-muted-foreground">{state.error ?? t("usageLimits.notReadYet")}</span>}
        {snapshot && <span className="text-[11px] text-muted-foreground">{updatedLabel(snapshot, now)}</span>}
      </PopoverContent>
    </Popover>
  );
}
