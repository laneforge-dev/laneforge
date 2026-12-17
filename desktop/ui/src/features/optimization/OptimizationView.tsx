import { agentLabel } from "../agentCatalog/agentCatalogStore";
import { ChevronRight } from "lucide-react";
import { useEffect, useState } from "react";
import { toast } from "sonner";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { KpiStrip } from "../../components/KpiStrip";
import { Segmented } from "../../components/Segmented";
import { Page } from "../../components/shell/Page";
import { Topbar } from "../../components/shell/Topbar";
import { StatusDot } from "../../components/StatusDot";
import { formatCost, formatTokens } from "../../lib/format";
import { laneRoute } from "../../router/route";
import { navigate } from "../../router/useRoute";
import { useStore } from "../../state/createStore";
import { cacheShare } from "../costs/costStats";
import { applyInsight, costsStore, loadCosts } from "../costs/costsStore";
import { laneTitle } from "../repositories/laneModel";
import { useRepositoryLanes } from "../repositories/useRepositoryLanes";
import { openSettings } from "../settings/SettingsView";
import { BusyLabel } from "../../components/BusyLabel";

const sectionHead = "mb-3 flex flex-wrap items-center gap-2";
const countClass = "min-w-5 rounded-full bg-raised px-2 py-px text-center text-[11px] text-muted-foreground tabular-nums";

function impact(before: number | null, after: number | null): string {
  return before && after !== null ? `${Math.round(((after - before) / before) * 100)}%` : "—";
}

export function OptimizationView() {
  const { period, summary, loading } = useStore(costsStore);
  const range = period === "30d" ? "30d" : "week";
  const [applying, setApplying] = useState<string | null>(null);

  const apply = async (kind: string) => {
    setApplying(kind);
    try {
      await applyInsight(kind);
      toast.success("Applied to new agent runs");
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "The optimization could not be applied.");
    } finally {
      setApplying(null);
    }
  };

  useEffect(() => {
    if (period !== range || !summary) {
      void loadCosts(range);
    }
  }, []);

  const { bySession } = useRepositoryLanes();
  const open = (summary?.insights ?? []).filter((insight) => !insight.agentId || bySession.has(insight.agentId));
  const potential = open.reduce((sum, insight) => sum + (insight.savingsUsd ?? 0), 0);
  const comparisons = summary?.optimizations.filter((comparison) => comparison.optimizedSamples > 0 || comparison.conciseSamples > 0) ?? [];
  const unit = range === "week" ? "week" : "month";

  return (
    <section className="flex h-full min-w-0 flex-col">
      <Topbar title="Optimization" subtitle="Spend less without hiding useful engineering work">
        <Segmented
          label="Period"
          value={range}
          onChange={(next) => void loadCosts(next)}
          options={[
            { value: "week", label: "7 days" },
            { value: "30d", label: "30 days" }
          ]}
        />
        <Button onClick={() => openSettings("agent-defaults")}>Edit defaults</Button>
      </Topbar>
      <Page>
        {!summary ? (
          <p className="text-muted-foreground">{loading ? "Loading optimization data…" : "No usage yet."}</p>
        ) : (
          <div className="grid grid-cols-1 gap-5">
            <KpiStrip
              label="Optimization summary"
              items={[
                { label: "Saved", value: "—", valueClassName: "text-good", detail: "shown once optimized runs are measured" },
                { label: "Potential", value: formatCost(potential), detail: `per ${unit} from ${open.length} open findings` },
                {
                  label: "Cache hit rate",
                  value: `${Math.round(cacheShare(summary) * 100)}%`,
                  detail: `of ${formatTokens(summary.tokens)} tokens`
                },
                {
                  label: "One-shot edits",
                  value: summary.oneShotEditRate != null ? `${Math.round(summary.oneShotEditRate * 100)}%` : "—",
                  detail: "edits that needed no retry"
                },
                {
                  label: "Retry cost",
                  value: summary.retryCostUsd != null ? formatCost(summary.retryCostUsd) : "—",
                  detail:
                    summary.retryCostUsd != null && summary.totalUsd > 0
                      ? `${Math.round((summary.retryCostUsd / summary.totalUsd) * 100)}% of spend`
                      : "failed turns and retries"
                }
              ]}
            />
            <section aria-labelledby="opportunities-title">
              <div className={sectionHead}>
                <h3 id="opportunities-title" className="text-[13px]">
                  Opportunities
                </h3>
                <small className={countClass}>{open.length}</small>
                <span className="text-xs text-muted-foreground">Ordered by projected savings</span>
              </div>
              <div className="rounded-[var(--r-md)] border border-line bg-surface px-4 py-1">
                {open.length === 0 && <p className="py-4 text-muted-foreground">No waste found in this period.</p>}
                {[...open]
                  .sort((left, right) => (right.savingsUsd ?? 0) - (left.savingsUsd ?? 0))
                  .map((insight, index) => {
                    const lane = insight.agentId ? bySession.get(insight.agentId) : undefined;
                    return (
                      <div
                        key={`${insight.kind}-${insight.agentId ?? index}`}
                        className="grid grid-cols-[12px_minmax(0,1fr)_auto_96px] items-center gap-3 border-b border-line py-3 last:border-b-0 max-[780px]:grid-cols-[12px_minmax(0,1fr)_auto]"
                      >
                        <StatusDot tone={insight.severity === "High" ? "failed" : "waiting"} className="justify-self-center" />
                        <div className="grid min-w-0 gap-1">
                          <strong>{insight.title}</strong>
                          <small className="text-muted-foreground">
                            {lane ? `${laneTitle(lane)} · ` : ""}
                            {insight.detail}
                          </small>
                        </div>
                        <Badge className="justify-self-end">
                          {insight.savingsUsd ? `${insight.measured ? "" : "≈"}${formatCost(insight.savingsUsd)}/${unit}` : insight.severity}
                        </Badge>
                        {insight.setting ? (
                          <Button
                            variant="default"
                            className="w-24 max-[780px]:col-start-2 max-[780px]:justify-self-start"
                            disabled={applying === insight.kind}
                            onClick={() => void apply(insight.kind)}
                          >
                            <BusyLabel busy={applying === insight.kind} label="Apply" busyLabel="Applying…" />
                          </Button>
                        ) : lane ? (
                          <Button className="w-24 max-[780px]:col-start-2 max-[780px]:justify-self-start" onClick={() => navigate(laneRoute(lane.repositoryId, lane.id))}>
                            Inspect
                          </Button>
                        ) : (
                          <span />
                        )}
                      </div>
                    );
                  })}
              </div>
            </section>
            <details className="group">
              <summary className={`${sectionHead} min-h-7 cursor-pointer list-none [&::-webkit-details-marker]:hidden`}>
                <h3 className="text-[13px]">Measured results</h3>
                <small className={countClass}>{comparisons.length}</small>
                <span className="text-xs text-muted-foreground">Average output tokens per turn, before and after</span>
                <ChevronRight className="ml-auto size-4 text-muted-foreground transition-[rotate] group-open:rotate-90" aria-hidden="true" />
              </summary>
              <div className="rounded-[var(--r-md)] border border-line bg-surface px-4">
                <div className="grid grid-cols-[minmax(120px,1fr)_100px_100px_90px] gap-3 border-b border-line py-3 text-[11px] text-muted-foreground">
                  <span>Model</span>
                  <span>Before</span>
                  <span>Now</span>
                  <span>Impact</span>
                </div>
                {comparisons.length === 0 && <p className="py-4 text-muted-foreground">No optimized runs yet.</p>}
                {comparisons.map((comparison) => {
                  const after = comparison.optimizedOutputTokens ?? comparison.conciseOutputTokens;
                  return (
                    <div
                      key={`${comparison.agent}:${comparison.model}`}
                      className="grid grid-cols-[minmax(120px,1fr)_100px_100px_90px] items-center gap-3 border-b border-line py-3 last:border-b-0"
                    >
                      <div className="grid min-w-0 gap-1">
                        <strong className="truncate font-mono">{comparison.model}</strong>
                        <small className="text-muted-foreground">{agentLabel(comparison.agent)}</small>
                      </div>
                      <span className="font-mono">{comparison.standardOutputTokens === null ? "—" : formatTokens(comparison.standardOutputTokens)}</span>
                      <span className="font-mono text-good">{formatTokens(after)}</span>
                      <strong className="font-mono text-warn">{impact(comparison.standardOutputTokens, after)}</strong>
                    </div>
                  );
                })}
              </div>
            </details>
          </div>
        )}
      </Page>
    </section>
  );
}
