import { useMemo, useState } from "react";
import { RefreshCw } from "lucide-react";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Progress } from "@/components/ui/progress";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Skeleton } from "@/components/ui/skeleton";
import { t, type MessageKey } from "@/i18n";
import { cn } from "@/lib/utils";
import { EmptyState } from "../../components/EmptyState";
import { Segmented } from "../../components/Segmented";
import { LaneName } from "../../components/lanes/LaneName";
import { Callout } from "../../components/Callout";
import { catalogAgents, useAgentCatalog, useAgentLabel } from "../../domain/agentCatalog/agentCatalogStore";
import { allAgents, usageRangeStart, usageRanges, usageRows, usageShareLabel, usageTotals, type UsageRange, type UsageRow } from "../../domain/usageLimits/repositoryUsage";
import { useUsageLimits } from "../../domain/usageLimits/usageLimitsStore";
import { formatCost, formatTokens } from "../../lib/format";
import { useNow } from "../../lib/useNow";
import { laneRoute } from "../../router/route";
import { navigate } from "../../router/useRoute";
import { useRepositoryUsage } from "./useRepositoryUsage";

const rangeLabels: Record<UsageRange, MessageKey> = {
  session: "repositories.usage.range.session",
  week: "repositories.usage.range.week",
  month: "repositories.usage.range.month"
};

const columns = "grid grid-cols-[minmax(0,1fr)_minmax(64px,120px)_72px_minmax(96px,140px)_64px] items-center gap-4 px-3";

function UsageTableRow({ row, agentLabel }: { row: UsageRow; agentLabel: (agentId: string) => string }) {
  const { lane } = row;
  const share = usageShareLabel(row.percent);
  const open = () => navigate(laneRoute(lane.repositoryId, lane.laneId));
  return (
    <div
      role="row"
      data-testid="repository-usage-row"
      data-removed={lane.removed || undefined}
      onClick={lane.removed ? undefined : open}
      className={cn(columns, "min-h-9 rounded-md py-1.5 text-[13px] transition-colors duration-fast", lane.removed ? "text-muted-foreground" : "cursor-pointer hover:bg-raised")}
    >
      <span role="cell" className="flex min-w-0 items-center gap-2">
        {lane.removed ? (
          <LaneName name={lane.laneName} branch={lane.branch} />
        ) : (
          <Button
            type="button"
            variant="ghost"
            size="xs"
            onClick={(event) => {
              event.stopPropagation();
              open();
            }}
            className="h-auto min-h-0 min-w-0 shrink justify-start px-0 text-[13px] font-normal text-text hover:shadow-none active:scale-100"
          >
            <LaneName name={lane.laneName} branch={lane.branch} />
          </Button>
        )}
        {lane.removed && <Badge variant="secondary">{t("repositories.usage.deleted")}</Badge>}
      </span>
      <span role="cell" className="truncate text-[12px] text-muted-foreground">
        {agentLabel(lane.agentId)}
      </span>
      <span role="cell" className="text-right font-mono text-[12px] tabular-nums">
        {formatTokens(lane.tokens)}
      </span>
      <span role="cell" className="flex items-center gap-2">
        <Progress value={row.percent} aria-label={t("repositories.usage.shareLabel", { share })} className="flex-1" indicatorClassName="bg-muted-foreground" />
        <span className="w-9 text-right font-mono text-[12px] tabular-nums">{share}</span>
      </span>
      <span role="cell" className="text-right font-mono text-[12px] tabular-nums">
        {formatCost(lane.costUsd, lane.costEstimated)}
      </span>
    </div>
  );
}

function UsageLoading() {
  return (
    <div role="status" className="grid gap-2 px-3 py-2">
      <span className="text-xs text-muted-foreground">{t("repositories.usage.loading")}</span>
      <Skeleton className="h-[26px] w-2/3" />
      <Skeleton className="h-[26px] w-1/2" />
      <Skeleton className="h-[26px] w-3/5" />
    </div>
  );
}

function UsageError({ message, onRetry }: { message: string; onRetry: () => void }) {
  return (
    <Callout
      role="alert"
      tone="error"
      title={t("repositories.usage.errorTitle")}
      action={
        <Button size="sm" variant="outline" onClick={onRetry}>
          <RefreshCw aria-hidden="true" />
          {t("repositories.usage.retry")}
        </Button>
      }
    >
      {message}
    </Callout>
  );
}

export function RepositoryUsageTab({ repositoryId }: { repositoryId: string }) {
  const [range, setRange] = useState<UsageRange>("session");
  const [agent, setAgent] = useState<string>(allAgents);
  const limits = useUsageLimits();
  const catalog = useAgentCatalog();
  const agentLabel = useAgentLabel();
  const now = useNow(60_000);
  const limitedAgents = catalogAgents(catalog).filter((entry) => entry.hasUsageLimits);
  const from = usageRangeStart(range, limits.agents, agent, now);
  const usage = useRepositoryUsage({ from, repositoryId, ...(agent === allAgents ? {} : { agent }) });
  const rows = useMemo(() => usageRows(usage.response), [usage.response]);
  const totals = usageTotals(rows);
  const total =
    totals.costUsd === null
      ? t("repositories.usage.totalTokens", { tokens: formatTokens(totals.tokens) })
      : t("repositories.usage.total", { tokens: formatTokens(totals.tokens), cost: formatCost(totals.costUsd, totals.costEstimated) });

  return (
    <div className="flex min-h-0 flex-1 flex-col">
      <div className="flex flex-none flex-wrap items-center gap-3 px-6 py-2.5 max-[720px]:px-3.5">
        <Segmented
          compact
          label={t("repositories.usage.range.label")}
          value={range}
          onChange={setRange}
          options={usageRanges.map((value) => ({ value, label: t(rangeLabels[value]) }))}
        />
        <Select value={agent} onValueChange={setAgent}>
          <SelectTrigger aria-label={t("repositories.usage.agent.label")} className="h-7 min-h-7 w-auto max-w-44 min-w-32 py-0 text-[12.5px]">
            <SelectValue />
          </SelectTrigger>
          <SelectContent>
            <SelectItem value={allAgents}>{t("repositories.usage.agent.all")}</SelectItem>
            {limitedAgents.map((entry) => (
              <SelectItem key={entry.agentId} value={entry.agentId}>
                {agentLabel(entry.agentId)}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
        {rows.length > 0 && (
          <span data-testid="repository-usage-total" className="ml-auto flex-none font-mono text-[12px] text-muted-foreground tabular-nums">
            {total}
          </span>
        )}
      </div>
      <div className="min-h-0 flex-1 overflow-y-auto">
        <div className="grid gap-3 px-3 py-3 max-[720px]:px-0.5">
          {usage.error && <UsageError message={usage.error} onRetry={usage.retry} />}
          {!usage.error && usage.loading && rows.length === 0 && <UsageLoading />}
          {!usage.error && !usage.loading && rows.length === 0 && (
            <EmptyState title={t("repositories.usage.empty.title")} body={t("repositories.usage.empty.body")} />
          )}
          {rows.length > 0 && (
            <>
              <div role="table" aria-label={t("repositories.usage.tableLabel")} className="grid gap-0.5">
                <div role="rowgroup">
                  <div role="row" className={cn(columns, "pb-1 text-[11px] text-muted-foreground")}>
                    <span role="columnheader">{t("repositories.usage.column.lane")}</span>
                    <span role="columnheader">{t("repositories.usage.column.agent")}</span>
                    <span role="columnheader" className="text-right">
                      {t("repositories.usage.column.tokens")}
                    </span>
                    <span role="columnheader">{t("repositories.usage.column.share")}</span>
                    <span role="columnheader" className="text-right">
                      {t("repositories.usage.column.cost")}
                    </span>
                  </div>
                </div>
                <div role="rowgroup" className="grid gap-0.5">
                  {rows.map((row) => (
                    <UsageTableRow key={row.key} row={row} agentLabel={agentLabel} />
                  ))}
                </div>
              </div>
              <p className="px-3 text-[11px] text-muted-foreground">{t("repositories.usage.footnote")}</p>
            </>
          )}
        </div>
      </div>
    </div>
  );
}
