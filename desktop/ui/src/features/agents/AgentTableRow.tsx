import { cn } from "@/lib/utils";
import { useState } from "react";
import type { AgentSession } from "../../api/types/agents";
import { StatusDot } from "../../components/StatusDot";
import { estimatedCostHint, formatCost, shortAge, vendorLabel } from "../../lib/format";
import { navigate } from "../../router/useRoute";
import { AgentRowMenu } from "./AgentRowMenu";
import type { SessionState } from "./sessionState";

interface AgentTableRowProps {
  session: AgentSession;
  state: SessionState;
  branch: string;
  now: number;
  selected: boolean;
  onSelect: (selected: boolean) => void;
}

export const agentGridClass =
  "grid grid-cols-[28px_10px_minmax(0,1fr)_56px_minmax(0,210px)_56px_56px_32px] items-center gap-x-4 px-4 py-3 max-[780px]:grid-cols-[44px_10px_minmax(0,1fr)_auto_44px] max-[780px]:gap-x-3";

export function AgentTableRow({ session, state, branch, now, selected, onSelect }: AgentTableRowProps) {
  const title = session.title ?? "Untitled session";
  const [menuOpen, setMenuOpen] = useState(false);
  return (
    <div
      className={cn("relative border-t border-line hover:bg-raised", agentGridClass, selected && "bg-raised")}
      onContextMenu={(event) => {
        event.preventDefault();
        setMenuOpen(true);
      }}
    >
      <label className="relative z-[1] grid size-7 cursor-pointer place-items-center max-[780px]:size-11">
        <input
          type="checkbox"
          aria-label={`Select ${title}`}
          checked={selected}
          onChange={(event) => onSelect(event.target.checked)}
          className="accent-[var(--accent)]"
        />
      </label>
      <StatusDot tone={state.tone} className="justify-self-center" />
      <div className="grid min-w-0 gap-1">
        <button
          type="button"
          onClick={() => navigate({ name: "agent", id: session.id })}
          className="group cursor-pointer text-left after:absolute after:inset-0"
        >
          <strong className="[overflow-wrap:anywhere] group-hover:text-brand-ink">{title}</strong>
        </button>
        <small className={cn("text-muted-foreground", state.tone === "waiting" && "text-brand-ink")}>{state.label}</small>
      </div>
      <span className="text-xs text-muted-foreground max-[780px]:hidden">{vendorLabel(session.vendor).replace(" Code", "")}</span>
      <code className="truncate text-xs text-muted-foreground max-[780px]:hidden">{branch}</code>
      <small className="justify-self-end text-right text-xs text-muted-foreground tabular-nums">{shortAge(session.updatedAt, now)}</small>
      <small
        className="justify-self-end text-right font-mono text-xs text-muted-foreground tabular-nums max-[780px]:hidden"
        title={session.costEstimated ? estimatedCostHint : undefined}
      >
        {formatCost(session.totalCostUsd, session.costEstimated)}
      </small>
      <AgentRowMenu session={session} title={title} open={menuOpen} onOpenChange={setMenuOpen} />
    </div>
  );
}
