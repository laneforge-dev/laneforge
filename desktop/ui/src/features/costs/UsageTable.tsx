import { useState } from "react";
import { cn } from "@/lib/utils";
import { RepoGroupToggle } from "../../components/RepoGroupToggle";
import { estimatedCostHint, formatCost, formatTokens, vendorLabel } from "../../lib/format";
import { navigate } from "../../router/useRoute";
import type { RepositoryCostGroup } from "./costView";

interface UsageTableProps {
  groups: RepositoryCostGroup[];
  total: number;
}

const gridClass =
  "grid grid-cols-[minmax(0,1fr)_64px_120px_64px_72px_92px] items-center gap-x-4 px-4 py-3 max-[780px]:grid-cols-[minmax(0,1fr)_auto]";

export function UsageTable({ groups, total }: UsageTableProps) {
  const [closed, setClosed] = useState<Set<string>>(() => new Set(groups.slice(2).map((group) => group.name)));
  const toggle = (name: string) =>
    setClosed((current) => {
      const next = new Set(current);
      if (!next.delete(name)) {
        next.add(name);
      }
      return next;
    });

  return (
    <div className="overflow-hidden rounded-[var(--r-md)] border border-line bg-surface">
      <div className={cn(gridClass, "border-b border-line text-[11px] text-muted-foreground max-[780px]:hidden")} aria-hidden="true">
        <span>Session</span>
        <span>Agent</span>
        <span>Model</span>
        <span className="text-right">Tokens</span>
        <span className="text-right">Cost</span>
        <span>Outcome</span>
      </div>
      {groups.length === 0 && <p className="px-4 py-8 text-center text-muted-foreground">No sessions spent anything in this period.</p>}
      {groups.map((group) => {
        const open = !closed.has(group.name);
        return (
          <section key={group.name} className="border-b border-line last:border-b-0">
            <RepoGroupToggle
              band
              name={group.name}
              meta={`${group.rows.length} ${group.rows.length === 1 ? "session" : "sessions"}`}
              expanded={open}
              onToggle={() => toggle(group.name)}
            >
              <span className="ml-auto flex items-baseline gap-2 pr-[108px] max-[780px]:pr-0">
                <strong className="font-mono">{formatCost(group.costUsd)}</strong>
                <small className="text-muted-foreground">{total > 0 ? Math.round((group.costUsd / total) * 100) : 0}%</small>
              </span>
            </RepoGroupToggle>
            {open &&
              group.rows.map((row) => (
                <button
                  key={row.id}
                  type="button"
                  onClick={() => navigate({ name: "agent", id: row.id })}
                  className={cn(gridClass, "w-full cursor-pointer border-t border-line text-left hover:bg-raised")}
                >
                  <strong className="truncate font-medium">{row.title}</strong>
                  <span className="text-xs text-muted-foreground max-[780px]:hidden">
                    {row.vendor ? vendorLabel(row.vendor).replace(" Code", "") : "—"}
                  </span>
                  <span className="truncate font-mono text-xs text-muted-foreground max-[780px]:hidden">{row.model ?? "—"}</span>
                  <span className="text-right font-mono text-xs text-muted-foreground tabular-nums max-[780px]:hidden">{formatTokens(row.tokens)}</span>
                  <strong className="text-right font-mono tabular-nums" title={row.estimated ? estimatedCostHint : undefined}>
                    {formatCost(row.costUsd, row.estimated)}
                  </strong>
                  <span
                    className={cn(
                      "w-max rounded-full px-2 py-0.5 text-[10px] font-bold max-[780px]:hidden",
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
