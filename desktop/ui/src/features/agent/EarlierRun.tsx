import { ChevronRight } from "lucide-react";
import { useEffect, useState } from "react";
import type { AgentSession } from "../../api/types/agents";
import { markAgentRead, openAgentEvents } from "../../state/actions";
import type { LaneContext } from "./timeline/laneFiles";
import { RunEntries } from "./RunEntries";
import { runLabel } from "./runLabel";

export function EarlierRun({ run, number, context, focused, focusSequence }: {
  run: AgentSession;
  number: number;
  context: LaneContext | null;
  focused: boolean;
  focusSequence: number | null;
}) {
  const [open, setOpen] = useState(focused);
  const label = runLabel(run, number);
  useEffect(() => {
    if (focused) {
      setOpen(true);
      void openAgentEvents(run.id).catch(() => undefined);
      void markAgentRead(run.id).catch(() => undefined);
    }
  }, [focused, run.id]);
  const toggle = () => {
    if (!open) void openAgentEvents(run.id).catch(() => undefined);
    setOpen(!open);
  };

  return (
    <section aria-label={`Run ${number}`}>
      <button type="button" aria-expanded={open} onClick={toggle} className="my-2 flex w-full cursor-pointer items-center gap-3 rounded-[6px] px-1 py-1 text-[11px] text-muted-foreground hover:text-text">
        <span className="h-px flex-1 bg-line" aria-hidden="true" />
        <ChevronRight className="size-3.5 flex-none transition-[rotate] duration-150 aria-expanded:rotate-90" strokeWidth={1.8} aria-hidden="true" />
        <span className="max-w-[70%] truncate">{label}</span>
        <span className="h-px flex-1 bg-line" aria-hidden="true" />
      </button>
      {open && <RunEntries run={run} number={number} context={context} focusSequence={focusSequence} />}
    </section>
  );
}
