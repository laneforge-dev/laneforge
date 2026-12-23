import { useMemo } from "react";
import { QuietCard } from "@/components/QuietCard";
import { StatusIcon, type StatusTone } from "@/components/StatusIcon";
import { RefreshCw } from "lucide-react";
import { toast } from "sonner";
import type { UsageLimitState, UsageLimitsSnapshot } from "../../api/types/usageLimits";
import { Badge } from "@/components/ui/badge";
import { IconAction } from "../IconAction";
import { DisplayText, t } from "@/i18n";
import { useAgentLabel } from "../../domain/agentCatalog/agentCatalogStore";
import { effectiveSnapshot, isLimitReachedNow, nextResetAt } from "../../domain/usageLimits/effectiveUsageLimits";
import { creditsLabel, planLabel, stateLabel, updatedLabel } from "../../domain/usageLimits/usageLimitFormat";
import { refreshUsageLimits, usageLimitsProblem, useUsageLimits } from "../../domain/usageLimits/usageLimitsStore";
import { UsageLimitWindowRow } from "./UsageLimitWindowRow";
import { useClock } from "./useClock";

const stateTones: Record<UsageLimitState, StatusTone | null> = {
  Available: "success",
  Stale: "warning",
  SignedOut: null,
  ApiKey: null,
  Unsupported: null,
  Unavailable: null,
  RateLimited: "error"
};

function StateBadge({ state }: { state: UsageLimitState }) {
  const tone = stateTones[state];
  return (
    <Badge variant="secondary">
      {tone && <StatusIcon tone={tone} className="size-3" />}
      {stateLabel(state)}
    </Badge>
  );
}

function AgentLimits({ snapshot, now, refreshing }: { snapshot: UsageLimitsSnapshot; now: number; refreshing: boolean }) {
  const agentLabel = useAgentLabel();
  const name = agentLabel(snapshot.agentId);
  const plan = planLabel(snapshot.plan);
  const titleId = `limits-panel-${snapshot.agentId}`;

  const refresh = async () => {
    try {
      await refreshUsageLimits(snapshot.agentId);
    } catch (error) {
      toast.error(usageLimitsProblem(error, t("limitsPanel.agent.refreshFailed", { agent: name })));
    }
  };

  return (
    <QuietCard
      compact
      role="region"
      aria-labelledby={titleId}
      data-testid={`limits-panel-agent-${snapshot.agentId}`}
      className="gap-2.5 px-3 py-2.5"
    >
      <div className="flex items-center gap-2">
        <h3 id={titleId} className="min-w-0 flex-1 truncate text-[13px] font-semibold">
          {name}
        </h3>
        {plan && <Badge variant="secondary">{plan}</Badge>}
        <StateBadge state={snapshot.state} />
        {isLimitReachedNow(snapshot) && (
          <Badge variant="secondary">
            <StatusIcon tone="error" className="size-3" />
            {t("usageLimits.limitReached")}
          </Badge>
        )}
      </div>
      {snapshot.windows.length > 0 && (
        <div>
          {snapshot.windows.map((window) => (
            <UsageLimitWindowRow key={window.id} window={window} now={now} />
          ))}
        </div>
      )}
      {snapshot.message && (
        <p className="text-[12px] text-muted-foreground">
          <DisplayText value={snapshot.message} />
        </p>
      )}
      {snapshot.windows.length === 0 && !snapshot.message && <p className="text-[12px] text-muted-foreground">{t("usageLimits.card.noLimits")}</p>}
      {snapshot.credits && <p className="text-[12px]">{creditsLabel(snapshot.credits)}</p>}
      <div className="flex items-center justify-between gap-3">
        <span className="text-[11px] text-muted-foreground">{updatedLabel(snapshot, now)}</span>
        <IconAction
          label={refreshing ? t("usageLimits.card.refreshing") : t("limitsPanel.agent.refresh")}
          accessibleLabel={t("limitsPanel.agent.refreshLabel", { agent: name })}
          loading={refreshing}
          onClick={() => void refresh()}
        >
          <RefreshCw aria-hidden="true" />
        </IconAction>
      </div>
    </QuietCard>
  );
}

export function LimitsPanel() {
  const state = useUsageLimits();
  const now = useClock(state.agents.length > 0 ? nextResetAt(state.agents, Date.now()) : null);
  const snapshots = useMemo(() => state.agents.map((snapshot) => effectiveSnapshot(snapshot, now)), [state.agents, now]);

  return (
    <div data-testid="limits-panel" className="grid gap-3">
      <h2 className="text-[14px] font-semibold">{t("limitsPanel.title")}</h2>
      {snapshots.length === 0 && <p className="text-[12px] text-muted-foreground">{state.error ?? t("usageLimits.notReadYet")}</p>}
      {snapshots.length > 0 && (
        <div className="grid gap-2.5">
          {snapshots.map((snapshot) => (
            <AgentLimits key={snapshot.agentId} snapshot={snapshot} now={now} refreshing={state.refreshing.includes(snapshot.agentId)} />
          ))}
        </div>
      )}
    </div>
  );
}
