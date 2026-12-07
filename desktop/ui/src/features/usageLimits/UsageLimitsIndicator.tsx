import type { AgentVendor } from "../../api/types/agents";
import { Button } from "@/components/ui/button";
import { Tooltip, TooltipContent, TooltipProvider, TooltipTrigger } from "@/components/ui/tooltip";
import { vendorLabel } from "../../lib/format";
import { navigate } from "../../router/useRoute";
import { compactWindows, severityTextClass, staleAge, updatedLabel, usageSummary } from "./usageLimitFormat";
import { snapshotFor, useUsageLimits } from "./usageLimitsStore";
import { UsageLimitMeter } from "./UsageLimitMeter";
import { UsageLimitWindowRow } from "./UsageLimitWindowRow";
import { useClock } from "./useClock";

interface UsageLimitsIndicatorProps {
  vendor: AgentVendor;
}

export function UsageLimitsIndicator({ vendor }: UsageLimitsIndicatorProps) {
  const state = useUsageLimits();
  const now = useClock();
  const snapshot = snapshotFor(state, vendor);
  const windows = snapshot ? compactWindows(snapshot) : [];
  const available = snapshot !== null && windows.length > 0;
  const label = available ? usageSummary(snapshot, now) : `${vendorLabel(vendor)} limits not available`;

  return (
    <TooltipProvider>
      <Tooltip>
        <TooltipTrigger asChild>
          <Button
            type="button"
            variant="ghost"
            size="sm"
            data-testid="usage-limits-indicator"
            aria-label={`${label}. Open limits`}
            className="gap-3 font-mono text-[11px]"
            onClick={() => navigate({ name: "limits" })}
          >
            {available ? (
              <>
                {snapshot.limitReached && <span className={severityTextClass.danger}>Limit reached</span>}
                {windows.map((window) => (
                  <UsageLimitMeter key={window.id} window={window} />
                ))}
                {staleAge(snapshot, now) && <span className="text-muted-foreground">{staleAge(snapshot, now)}</span>}
              </>
            ) : (
              <span className="text-muted-foreground">Limits n/a</span>
            )}
          </Button>
        </TooltipTrigger>
        <TooltipContent
          side="top"
          className="grid w-72 max-w-none gap-2.5 border border-line-strong bg-surface p-3 text-left text-[12px] font-normal text-text"
        >
          <div className="grid gap-0.5">
            <strong>{vendorLabel(vendor)} usage limits</strong>
            <span className="text-[11px] text-muted-foreground">Account-wide, shared by all sessions</span>
          </div>
          {snapshot && snapshot.windows.length > 0 && (
            <div>
              {snapshot.windows.map((window) => (
                <UsageLimitWindowRow key={window.id} window={window} now={now} />
              ))}
            </div>
          )}
          {snapshot?.message && <span className="text-muted-foreground">{snapshot.message}</span>}
          {!snapshot && <span className="text-muted-foreground">{state.error ?? "Not read yet"}</span>}
          {snapshot && <span className="text-[11px] text-muted-foreground">{updatedLabel(snapshot, now)}</span>}
        </TooltipContent>
      </Tooltip>
    </TooltipProvider>
  );
}
