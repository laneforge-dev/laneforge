import { Maximize2, Minimize2 } from "lucide-react";
import { useMemo, useRef, type Ref } from "react";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";
import type { AgentEvent, AgentSession } from "../../api/types/agents";
import type { PendingInput } from "../../api/types/pendingInputs";
import { Hint } from "../../components/Hint";
import { StatusDot } from "../../components/StatusDot";
import { vendorLabel } from "../../lib/format";
import { keyLabel } from "../../lib/keys";
import { navigate } from "../../router/useRoute";
import { ContinueButton } from "../agent/ContinueButton";
import { sessionState } from "../agents/sessionState";
import { chatTail, contextPercent } from "./cockpitSessions";
import { SessionApproval } from "./SessionApproval";
import { SessionChat } from "./SessionChat";
import { SessionComposer } from "./SessionComposer";
import { observedCardLabel } from "./observedCardLabel";

interface SessionCardProps {
  session: AgentSession;
  index: number;
  repositoryName: string;
  pending: PendingInput | undefined;
  events: AgentEvent[];
  expanded: boolean;
  onToggleExpanded: () => void;
  onFocusCard: () => void;
  inputRef: Ref<HTMLTextAreaElement>;
}

export function SessionCard({ session, index, repositoryName, pending, events, expanded, onToggleExpanded, onFocusCard, inputRef }: SessionCardProps) {
  const state = sessionState(session, pending);
  const entries = useMemo(() => chatTail(events, 12), [events]);
  const context = useMemo(() => contextPercent(events), [events]);
  const title = session.title ?? "Untitled session";
  const shortcut = index < 9 ? keyLabel({ key: `${index + 1}`, mod: true }) : null;
  const card = useRef<HTMLElement>(null);

  const focusComposerWhenManaged = (updated: AgentSession) => {
    if (updated.kind === "Managed") {
      requestAnimationFrame(() => card.current?.querySelector("textarea")?.focus({ preventScroll: true }));
    }
  };

  return (
    <article
      ref={card}
      data-session-card={session.id}
      tabIndex={-1}
      onFocus={onFocusCard}
      className={cn(
        "grid min-w-0 overflow-hidden rounded-[var(--r-md)] border border-line bg-surface outline-none focus:outline-2 focus:outline-offset-2 focus:outline-solid focus:outline-ring has-[textarea:focus]:outline-2 has-[textarea:focus]:outline-offset-2 has-[textarea:focus]:outline-solid has-[textarea:focus]:outline-ring",
        pending && "border-[color-mix(in_srgb,var(--accent)_62%,var(--line))]",
        expanded
          ? "col-span-full h-[clamp(360px,70vh,900px)] grid-rows-[auto_auto_minmax(0,1fr)] max-[780px]:col-span-1"
          : "grid-rows-[auto_minmax(0,1fr)]"
      )}
    >
      <header className="flex items-center justify-between gap-3 border-b border-line px-4 py-3 max-[780px]:flex-col max-[780px]:items-start">
        <div className="flex min-w-0 items-center gap-3">
          <StatusDot tone={state.tone} className="mt-[calc((1lh-8px)/2)] self-start" />
          <div className="min-w-0">
            <h3>
              <button type="button" className="cursor-pointer text-left [overflow-wrap:anywhere] hover:text-brand-ink" onClick={() => navigate({ name: "agent", id: session.id })}>
                {title}
              </button>
            </h3>
            <p className="text-muted-foreground">
              {vendorLabel(session.vendor)} · {repositoryName}
            </p>
          </div>
        </div>
        <div className="flex items-center gap-2 text-[11px] text-muted-foreground max-[780px]:w-full max-[780px]:justify-end">
          {shortcut && (
            <Hint label={`Jump to session (${shortcut})`}>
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
      {expanded && (
        <div className="flex justify-between gap-3 border-b border-line px-4 py-2 text-[11px] text-muted-foreground">
          <span>{state.label}</span>
        </div>
      )}
      <div className="grid min-h-0 grid-rows-[minmax(0,1fr)_auto]">
        <SessionChat
          entries={entries}
          vendor={session.vendor}
          collapsed={!expanded}
          scrollable={expanded}
          footer={pending ? <SessionApproval input={pending} /> : undefined}
        />
        {session.kind === "Observed" ? (
          <div className="flex flex-wrap items-center justify-between gap-3 border-t border-line bg-surface p-3 text-[11px] text-muted-foreground">
            <span>{observedCardLabel(session)}</span>
            <div className="flex flex-wrap items-center gap-2">
              <ContinueButton session={session} onContinued={focusComposerWhenManaged} />
              <Button onClick={() => navigate({ name: "agent", id: session.id })}>Open session</Button>
            </div>
          </div>
        ) : (
          <SessionComposer session={session} compact={!expanded} inputRef={inputRef} />
        )}
      </div>
    </article>
  );
}
