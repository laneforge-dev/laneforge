import { Maximize2, Minimize2 } from "lucide-react";
import { useMemo, useRef, type Ref } from "react";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";
import type { AgentEvent, AgentSession } from "../../api/types/agents";
import type { PendingInput } from "../../api/types/pendingInputs";
import { Hint } from "../../components/Hint";
import { StatusDot } from "../../components/StatusDot";
import { keyLabel } from "../../lib/keys";
import { laneRoute } from "../../router/route";
import { navigate } from "../../router/useRoute";
import { waitingLabel } from "../agents/sessionState";
import { ContinueButton } from "../agent/ContinueButton";
import { changedFileCount, laneStatusLabel, laneTone, type LaneEntry } from "../repositories/laneModel";
import { chatTail, contextPercent, laneKey } from "./cockpitLanes";
import { observedCardLabel } from "./observedCardLabel";
import { SessionApproval } from "./SessionApproval";
import { SessionChat } from "./SessionChat";
import { SessionComposer } from "./SessionComposer";

interface LaneCardProps {
  lane: LaneEntry;
  run: AgentSession | undefined;
  index: number;
  pending: PendingInput | undefined;
  events: AgentEvent[];
  expanded: boolean;
  onToggleExpanded: () => void;
  onFocusCard: () => void;
  inputRef: Ref<HTMLTextAreaElement>;
}

function laneMeta(lane: LaneEntry): string {
  const files = changedFileCount(lane);
  return [
    lane.repositoryName,
    lane.branch,
    `${files} changed ${files === 1 ? "file" : "files"}`
  ]
    .filter(Boolean)
    .join(" · ");
}

export function LaneCard({ lane, run, index, pending, events, expanded, onToggleExpanded, onFocusCard, inputRef }: LaneCardProps) {
  const entries = useMemo(() => chatTail(events, 12), [events]);
  const context = useMemo(() => contextPercent(events), [events]);
  const shortcut = index < 9 ? keyLabel({ key: `${index + 1}`, mod: true }) : null;
  const status = pending ? waitingLabel(pending) : laneStatusLabel(lane.status);
  const open = () => navigate(laneRoute(lane.repositoryId, lane.id));
  const card = useRef<HTMLElement>(null);
  const canMessage = run && !lane.isMain && run.kind === "Managed";
  const canContinue = run && !lane.isMain && run.kind === "Observed";
  const focusComposerWhenManaged = (updated: AgentSession) => {
    if (updated.kind === "Managed") {
      requestAnimationFrame(() => card.current?.querySelector("textarea")?.focus({ preventScroll: true }));
    }
  };

  return (
    <article
      ref={card}
      data-lane-card={laneKey(lane)}
      aria-label={`Lane ${lane.name}`}
      tabIndex={-1}
      onFocus={onFocusCard}
      className={cn(
        "grid min-w-0 overflow-hidden rounded-[var(--r-md)] border border-line bg-surface outline-none",
        pending && "border-[color-mix(in_srgb,var(--accent)_62%,var(--line))]",
        expanded ? "col-span-full h-[620px] grid-rows-[auto_auto_minmax(0,1fr)] max-[780px]:col-span-1" : "grid-rows-[auto_auto_auto]"
      )}
    >
      <header className="flex items-center justify-between gap-3 border-b border-line px-4 py-3 max-[780px]:flex-col max-[780px]:items-start">
        <div className="flex min-w-0 items-center gap-3">
          <StatusDot tone={laneTone(lane.status)} className="mt-[calc((1lh-8px)/2)] self-start" />
          <div className="min-w-0">
            <h3>
              <button type="button" className="cursor-pointer text-left [overflow-wrap:anywhere] hover:text-brand-ink" onClick={open}>
                {lane.name}
              </button>
            </h3>
            <p className="text-muted-foreground [overflow-wrap:anywhere]">{laneMeta(lane)}</p>
          </div>
        </div>
        <div className="flex items-center gap-2 text-[11px] text-muted-foreground max-[780px]:w-full max-[780px]:justify-end">
          {shortcut && (
            <Hint label={`Jump to lane (${shortcut})`}>
              <kbd className="font-mono tracking-[.04em]">{shortcut}</kbd>
            </Hint>
          )}
          {context !== null && <span>{context}%</span>}
          <Hint label={expanded ? "Restore" : "Expand to full width"}>
            <Button
              variant="ghost"
              size="icon-sm"
              aria-pressed={expanded}
              aria-label={expanded ? "Restore" : "Expand to full width"}
              onClick={onToggleExpanded}
            >
              {expanded ? <Minimize2 strokeWidth={1.8} /> : <Maximize2 strokeWidth={1.8} />}
            </Button>
          </Hint>
        </div>
      </header>
      <div className="flex justify-between gap-3 border-b border-line px-4 py-2 text-[11px] text-muted-foreground">
        <span>{status}</span>
      </div>
      <div className="grid min-h-0 grid-rows-[minmax(0,1fr)_auto]">
        <SessionChat
          entries={entries}
          agentId={run?.agentId ?? "claude-code"}
          collapsed={!expanded}
          scrollable={expanded}
          footer={pending ? <SessionApproval input={pending} /> : undefined}
        />
        {canMessage && run ? (
          <SessionComposer session={run} name={lane.name} compact={!expanded} inputRef={inputRef} />
        ) : canContinue && run ? (
          <div className="flex flex-wrap items-center justify-between gap-3 border-t border-line bg-surface p-3 text-[11px] text-muted-foreground">
            <span>{observedCardLabel(run)}</span>
            <div className="flex flex-wrap items-center gap-2">
              <ContinueButton session={run} onContinued={focusComposerWhenManaged} />
              <Button onClick={open}>Open lane</Button>
            </div>
          </div>
        ) : (
          <div className="flex items-center justify-between gap-3 border-t border-line bg-surface p-3 text-[11px] text-muted-foreground">
            <span>{lane.isMain ? "Main lane · read-only" : run ? observedCardLabel(run) : "View only · running in your terminal"}</span>
            <Button onClick={open}>Open lane</Button>
          </div>
        )}
      </div>
    </article>
  );
}
