import { useMemo, useState } from "react";
import type { AgentSession } from "../../api/types/agents";
import { BusyLabel } from "../../components/BusyLabel";
import { loadOlderAgentEvents } from "../../state/actions";
import { useStore } from "../../state/createStore";
import { agentEventsStore, agentHistoryStore } from "../../state/stores";
import { buildTimeline } from "./timeline/buildTimeline";
import type { LaneContext } from "./timeline/laneFiles";
import { TimelineList } from "./TimelineList";

const noEvents: never[] = [];

export function RunEntries({ run, number, context, focusSequence }: {
  run: AgentSession;
  number: number;
  context: LaneContext | null;
  focusSequence: number | null;
}) {
  const events = useStore(agentEventsStore)[run.id] ?? noEvents;
  const history = useStore(agentHistoryStore)[run.id];
  const items = useMemo(() => buildTimeline(events), [events]);
  const [loadingOlder, setLoadingOlder] = useState(false);

  if (!history) {
    return <p role="status" className="my-2 text-center text-xs text-muted-foreground">Loading run {number}…</p>;
  }

  const loadOlder = () => {
    setLoadingOlder(true);
    void loadOlderAgentEvents(run.id).catch(() => undefined).finally(() => setLoadingOlder(false));
  };

  return (
    <>
      {history.hasOlder && (
        <button type="button" className="mx-auto mb-3 block cursor-pointer text-xs text-muted-foreground underline disabled:cursor-default" disabled={loadingOlder} onClick={loadOlder}>
          <BusyLabel busy={loadingOlder} label="Load earlier messages" busyLabel="Loading earlier messages…" />
        </button>
      )}
      <TimelineList events={events} items={items} context={context} agentId={run.agentId} label={`Run ${number} conversation`} focusable={focusSequence !== null} />
    </>
  );
}
