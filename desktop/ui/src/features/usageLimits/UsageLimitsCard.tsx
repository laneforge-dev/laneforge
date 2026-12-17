import { CircleAlert, Info, LoaderCircle, RefreshCw } from "lucide-react";
import { toast } from "sonner";
import type { UsageLimitState, UsageLimitsSnapshot } from "../../api/types/usageLimits";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardAction, CardContent, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import { creditsLabel, planLabel, providerName, stateLabel, updatedLabel } from "./usageLimitFormat";
import { refreshUsageLimits } from "./usageLimitsStore";
import { UsageLimitWindowRow } from "./UsageLimitWindowRow";
import { BusyLabel } from "../../components/BusyLabel";

interface UsageLimitsCardProps {
  snapshot: UsageLimitsSnapshot;
  refreshing: boolean;
  now: number;
}

const stateVariants: Record<UsageLimitState, "good" | "secondary" | "destructive" | "outline"> = {
  Available: "good",
  Stale: "secondary",
  SignedOut: "outline",
  ApiKey: "outline",
  Unsupported: "outline",
  Unavailable: "outline",
  RateLimited: "destructive"
};

export function UsageLimitsCard({ snapshot, refreshing, now }: UsageLimitsCardProps) {
  const name = providerName(snapshot);
  const plan = planLabel(snapshot.plan);
  const hasWindows = snapshot.windows.length > 0;
  const titleId = `usage-limits-${snapshot.agentId}`;

  const refresh = async () => {
    try {
      await refreshUsageLimits(snapshot.agentId);
    } catch (error) {
      toast.error(error instanceof Error ? error.message : `${name} limits could not be refreshed.`);
    }
  };

  return (
    <Card role="region" aria-labelledby={titleId} data-testid={`usage-limits-card-${snapshot.agentId}`}>
      <CardHeader>
        <CardTitle id={titleId}>{name}</CardTitle>
        <CardAction className="flex items-center gap-1.5">
          {plan && <Badge variant="default">{plan}</Badge>}
          <Badge variant={stateVariants[snapshot.state]}>{stateLabel(snapshot.state)}</Badge>
        </CardAction>
      </CardHeader>
      <CardContent className="grid gap-3">
        {snapshot.limitReached && (
          <p role="status" className="flex items-center gap-2 rounded-[var(--r-sm)] bg-warn-soft px-3 py-2 font-bold text-warn">
            <CircleAlert className="size-4 flex-none" aria-hidden="true" />
            Limit reached
          </p>
        )}
        {hasWindows && (
          <div>
            {snapshot.windows.map((window) => (
              <UsageLimitWindowRow key={window.id} window={window} now={now} />
            ))}
          </div>
        )}
        {snapshot.message && (
          <p className="flex items-start gap-2 text-xs text-muted-foreground">
            <Info className="mt-px size-3.5 flex-none" aria-hidden="true" />
            <span>{snapshot.message.text}</span>
          </p>
        )}
        {!hasWindows && !snapshot.message && <p className="text-xs text-muted-foreground">No limits reported yet.</p>}
        {snapshot.credits && <p className="text-xs">{creditsLabel(snapshot.credits)}</p>}
      </CardContent>
      <CardFooter className="justify-between gap-3 border-t border-line pt-3">
        <span className="text-[11px] text-muted-foreground">{updatedLabel(snapshot, now)}</span>
        <Button size="sm" variant="outline" disabled={refreshing} aria-label={`Refresh ${name} limits`} onClick={() => void refresh()}>
          {refreshing ? <LoaderCircle className="animate-spin" aria-hidden="true" /> : <RefreshCw aria-hidden="true" />}
          <BusyLabel busy={refreshing} label="Refresh" busyLabel="Refreshing…" />
        </Button>
      </CardFooter>
    </Card>
  );
}
