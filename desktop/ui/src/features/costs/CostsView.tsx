import { useEffect, useMemo } from "react";
import { KpiStrip, type Kpi } from "../../components/KpiStrip";
import { Segmented } from "../../components/Segmented";
import { Page } from "../../components/shell/Page";
import { Topbar } from "../../components/shell/Topbar";
import { StatusDot } from "../../components/StatusDot";
import { cn } from "@/lib/utils";
import { formatCost, formatCredits } from "../../lib/format";
import { navigate } from "../../router/useRoute";
import { useStore } from "../../state/createStore";
import { agentsStore, repositoriesStore } from "../../state/stores";
import { agentShortLabel, catalogAgents, useAgentCatalog } from "../agentCatalog/agentCatalogStore";
import { useRepositoryLanes } from "../repositories/useRepositoryLanes";
import { costPeriods, periodDays, type CostPeriod } from "./costPeriods";
import { dayBars } from "./costStats";
import { allAgents, costsStore, loadCosts } from "./costsStore";
import { budgetFor, groupByRepository, laneCostRows, percentChange, potentialSavings, repositoryShares, runCosts, shares, agentShares } from "./costView";
import { ShareBreakdown } from "./ShareBreakdown";
import { TrendCard } from "./TrendCard";
import { UsageTable } from "./UsageTable";

const refreshDelay = 5_000;

const previousLabels: Record<CostPeriod, string> = {
  today: "yesterday",
  week: "previous 7 days",
  "30d": "previous 30 days",
  month: "previous period"
};

function plural(count: number, word: string, many = `${word}s`): string {
  return `${count} ${count === 1 ? word : many}`;
}

function hourBars(hours: { key: string; costUsd: number }[]): { label: string; costUsd: number }[] {
  const byHour = new Map(hours.map((bucket) => [bucket.key.slice(-2), bucket.costUsd]));
  return Array.from({ length: 24 }, (_, hour) => {
    const label = String(hour).padStart(2, "0");
    return { label, costUsd: byHour.get(label) ?? 0 };
  });
}

function dayLabel(day: string, period: CostPeriod): string {
  const date = new Date(`${day}T00:00:00`);
  return period === "week"
    ? date.toLocaleDateString("en-US", { weekday: "short" })
    : date.toLocaleDateString("en-US", { month: "short", day: "numeric" });
}

export function CostsView() {
  const { period, agent, summary, loading, error } = useStore(costsStore);
  const catalog = useAgentCatalog();
  const agents = useStore(agentsStore);
  const repositories = useStore(repositoriesStore);

  useEffect(() => {
    void loadCosts(period === "month" ? "week" : period);
  }, []);

  useEffect(() => {
    const timer = window.setTimeout(() => void loadCosts(), refreshDelay);
    return () => window.clearTimeout(timer);
  }, [agents]);

  const { bySession } = useRepositoryLanes();
  const runs = useMemo(() => (summary ? runCosts(summary, agents, bySession) : []), [summary, agents, bySession]);
  const rows = useMemo(() => laneCostRows(runs), [runs]);
  const groups = useMemo(() => groupByRepository(rows, repositories), [rows, repositories]);
  const total = summary?.totalUsd ?? 0;
  const change = percentChange(total, summary?.previous?.totalUsd);
  const budget = summary ? budgetFor(summary, period) : null;
  const savings = summary ? potentialSavings(summary) : 0;
  const yieldTotals = summary?.yield;
  const merged = summary?.sessions
    ? rows.filter((row) => row.outcome === "Merged").length
    : (summary?.lanes.filter((lane) => lane.yield === "Productive").length ?? 0);
  const abandonedRows = rows.filter((row) => row.outcome === "Abandoned");
  const abandoned = summary?.sessions ? abandonedRows.length : (summary?.lanes.filter((lane) => lane.yield === "Abandoned").length ?? 0);
  const abandonedUsd = summary?.sessions ? abandonedRows.reduce((sum, row) => sum + row.costUsd, 0) : (yieldTotals?.abandonedUsd ?? 0);
  const mergedUsd = summary?.sessions
    ? rows.filter((row) => row.outcome === "Merged").reduce((sum, row) => sum + row.costUsd, 0)
    : (yieldTotals?.productiveUsd ?? 0);
  const bars =
    period === "today" && summary?.hours && summary.hours.length > 0
      ? hourBars(summary.hours)
      : summary
        ? dayBars(summary, periodDays(period)).map((bar) => ({ label: dayLabel(bar.day, period), costUsd: bar.costUsd }))
        : [];

  const kpis: Kpi[] = [
    {
      label: "Spend",
      value: formatCost(total),
      detail:
        change === null ? (
          `No data for the ${previousLabels[period]}`
        ) : (
          <span className={change > 0 ? "text-warn" : "text-good"}>
            {change > 0 ? "↑" : "↓"} {Math.abs(change) > 999 ? ">999" : Math.abs(change)}% vs {previousLabels[period]}
          </span>
        )
    },
    budget
      ? {
          label: "Budget pace",
          value: `${Math.round((budget.spentUsd / Math.max(budget.limitUsd, 0.01)) * 100)}%`,
          detail: `of ${formatCost(budget.limitUsd)} budget · projected ${formatCost(budget.projectedUsd)}`,
          progress: (budget.spentUsd / Math.max(budget.limitUsd, 0.01)) * 100
        }
      : { label: "Budget pace", value: "—", detail: "No budget set for this period" },
    {
      label: "Cost per merged lane",
      value: merged > 0 ? formatCost(mergedUsd / merged) : "—",
      detail: `${plural(merged, "lane")} merged`
    },
    {
      label: "Abandoned lanes",
      value: formatCost(abandonedUsd),
      detail: abandoned > 0 ? `${plural(abandoned, "lane")} closed without merge` : "No abandoned lanes"
    }
  ];

  return (
    <section className="flex h-full min-w-0 flex-col">
      <Topbar
        title="Costs"
        subtitle={`${agent === allAgents ? "All agents" : agentShortLabel(agent, catalog)} · ${plural(rows.length, "lane")} · ${plural(groups.length, "repository", "repositories")}`}
      >
        <Segmented
          label="Period"
          value={period === "month" ? "week" : period}
          onChange={(next) => void loadCosts(next, agent)}
          options={costPeriods.map((option) => ({ value: option.value, label: option.label }))}
        />
      </Topbar>
      <Page>
        <div className={cn("grid grid-cols-1 gap-5", loading && summary && "opacity-60 transition-opacity")} aria-busy={loading}>
          <div className="flex flex-wrap items-center gap-3">
            <Segmented
              label="Agent filter"
              value={agent}
              onChange={(next) => void loadCosts(period, next)}
              options={[
                { value: allAgents, label: "All agents" },
                ...catalogAgents(catalog).map((entry) => ({ value: entry.agentId, label: agentShortLabel(entry.agentId, catalog) }))
              ]}
            />
          </div>
          {error && (
            <p role="alert" className="text-warn">
              {error}
            </p>
          )}
          {!summary ? (
            <p className="text-muted-foreground">{loading ? "Loading costs…" : "No costs yet."}</p>
          ) : (
            <>
              <KpiStrip label="Key figures" items={kpis} />
              <TrendCard title={period === "today" && summary.hours?.length ? "Hourly spend" : "Daily spend"} bars={bars} />
              <section aria-label="Breakdowns" className="grid grid-cols-3 gap-4 max-[780px]:grid-cols-1">
                <ShareBreakdown title="By agent" rows={agentShares(runs)} />
                <ShareBreakdown title="By model" rows={shares(summary.models.map((bucket) => ({ name: bucket.label ?? bucket.key, costUsd: bucket.costUsd })))} mono />
                <ShareBreakdown
                  title="By repository"
                  rows={repositoryShares(groups)}
                />
              </section>
              <button
                type="button"
                onClick={() => navigate({ name: "optimization" })}
                className="flex cursor-pointer items-center gap-3 rounded-[var(--r-md)] border border-line bg-surface px-4 py-3 text-left text-xs hover:border-line-strong"
              >
                <StatusDot tone="live" />
                <span>{savings > 0 ? `${formatCost(savings)} potential savings` : "No savings found in this period"}</span>
                <span className="ml-auto text-brand-ink">Optimization →</span>
              </button>
              <section aria-labelledby="repos-title">
                <div className="mb-3 flex items-center gap-2">
                  <h3 id="repos-title" className="text-[13px]">
                    Repositories
                  </h3>
                  <small className="min-w-5 rounded-full bg-raised px-2 py-px text-center text-[11px] text-muted-foreground tabular-nums">
                    {groups.length}
                  </small>
                </div>
                <UsageTable key={`${period}:${agent}`} groups={groups} total={total} />
              </section>
              <p className={cn("text-[11px] text-muted-foreground")}>
                {`Claude reports its own cost. Codex and older logs are estimated with list prices${summary.pricesAsOf ? ` from ${summary.pricesAsOf}` : ""}.`}
                {summary.codexCredits != null && ` ≈${formatCredits(summary.codexCredits)} Codex credits at standard rates.`}
              </p>
            </>
          )}
        </div>
      </Page>
    </section>
  );
}
