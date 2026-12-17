import { agentShortLabel } from "../agentCatalog/agentCatalogStore";
import { useState } from "react";
import { cn } from "@/lib/utils";
import { RepoGroupToggle } from "../../components/RepoGroupToggle";
import { estimatedCostHint, formatCost, formatTokens } from "../../lib/format";
import { laneRoute } from "../../router/route";
import { navigate } from "../../router/useRoute";
import type { RepositoryCostGroup } from "./costView";

interface UsageTableProps {
  groups: RepositoryCostGroup[];
  total: number;
}

const gridClass =
  "grid grid-cols-[minmax(0,1fr)_96px_minmax(120px,.25fr)_64px_72px_92px] items-center gap-x-4 px-4 py-3 @max-2xl/usage:grid-cols-[minmax(0,1fr)_auto]";

export function UsageTable({ groups, total }: UsageTableProps) {
  const [closed, setClosed] = useState<Set<string>>(() => new Set(groups.slice(2).map((group) => group.id)));
  const toggle = (id: string) =>
    setClosed((current) => {
      const next = new Set(current);
      if (!next.delete(id)) {
        next.add(id);
      }
      return next;
    });

  return (
    <div className="@container/usage overflow-hidden rounded-[var(--r-md)] border border-line bg-surface">
      <div className={cn(gridClass, "border-b border-line text-[11px] text-muted-foreground @max-2xl/usage:hidden")} aria-hidden="true">
        <span>Lane</span>
        <span>Agent</span>
        <span>Model</span>
        <span className="text-right">Tokens</span>
        <span className="text-right">Cost</span>
        <span>Outcome</span>
      </div>
      {groups.length === 0 && <p className="px-4 py-8 text-center text-muted-foreground">No lanes spent anything in this period.</p>}
      {groups.map((group) => {
        const open = !closed.has(group.id);
        return (
          <section key={group.id} className="border-b border-line last:border-b-0">
            <RepoGroupToggle
              band
              name={group.name}
              meta={`${group.lanes.length} ${group.lanes.length === 1 ? "lane" : "lanes"}`}
              expanded={open}
              onToggle={() => toggle(group.id)}
            >
              <span className="ml-auto flex items-baseline gap-2 pr-[108px] @max-2xl/usage:pr-0">
                <strong className="font-mono">{formatCost(group.costUsd)}</strong>
                <small className="text-muted-foreground">{total > 0 ? Math.round((group.costUsd / total) * 100) : 0}%</small>
              </span>
            </RepoGroupToggle>
            {open &&
              group.lanes.map((row) => (
                <button
                  key={row.key}
                  type="button"
                  disabled={row.deleted}
                  title={row.deleted ? "These lanes were deleted. Their spend still counts." : undefined}
                  onClick={() => navigate(laneRoute(row.repositoryId, row.laneId))}
                  className={cn(gridClass, "w-full border-t border-line text-left", row.deleted ? "text-muted-foreground" : "cursor-pointer hover:bg-raised")}
                >
                  <span className="grid min-w-0">
                    <strong className="truncate font-medium">{row.name}</strong>
                    <small className="text-[11px] text-muted-foreground">
                      {row.runs} {row.runs === 1 ? "run" : "runs"}
                    </small>
                  </span>
                  <span className="truncate text-xs text-muted-foreground @max-2xl/usage:hidden">
                    {row.agents.length > 0 ? row.agents.map((agent) => agentShortLabel(agent)).join(", ") : "—"}
                  </span>
                  <span className="truncate font-mono text-xs text-muted-foreground @max-2xl/usage:hidden">{row.model ?? "—"}</span>
                  <span className="text-right font-mono text-xs text-muted-foreground tabular-nums @max-2xl/usage:hidden">{formatTokens(row.tokens)}</span>
                  <strong className="text-right font-mono tabular-nums" title={row.estimated ? estimatedCostHint : undefined}>
                    {formatCost(row.costUsd, row.estimated)}
                  </strong>
                  <span
                    className={cn(
                      "w-max rounded-full px-2 py-0.5 text-[10px] font-bold @max-2xl/usage:hidden",
                      row.outcome === "Merged" ? "bg-good-soft text-good" : row.outcome === "Abandoned" ? "bg-warn-soft text-warn" : "bg-soft text-text"
                    )}
                  >
                    {row.outcome}
                  </span>
                </button>
              ))}
          </section>
        );
      })}
    </div>
  );
}
