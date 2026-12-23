import { useMemo, useState } from "react";
import type { AgentSession } from "../../api/types/agents";
import { t } from "@/i18n";
import { Button } from "../../components/ui/button";
import { loadOlderAgentEvents } from "../../state/actions";
import { useAgentEvents, useAgentHistory } from "../../state/useAgentEvents";
import { buildTimeline } from "../../domain/timeline/buildTimeline";
import type { LaneContext } from "../../domain/timeline/laneFiles";
import { TimelineList } from "./TimelineList";

export function RunEntries({ run, number, context, focusSequence }: {
  run: AgentSession;
  number: number;
  context: LaneContext | null;
  focusSequence: number | null;
}) {
  const events = useAgentEvents(run.id);
  const history = useAgentHistory(run.id);
  const items = useMemo(() => buildTimeline(events, context?.lane.worktreePath ?? null, run), [events, context?.lane.worktreePath, run]);
  const [loadingOlder, setLoadingOlder] = useState(false);

  if (!history) {
    return <p role="status" className="my-2 text-center text-xs text-muted-foreground">{t("agent.timeline.loadingRun", { number })}</p>;
  }

  const loadOlder = () => {
    setLoadingOlder(true);
    void loadOlderAgentEvents(run.id).catch(() => undefined).finally(() => setLoadingOlder(false));
  };

  return (
    <>
      {history.hasOlder && (
        <Button variant="link" size="xs" className="mx-auto mb-3 flex text-muted-foreground" loading={loadingOlder} onClick={loadOlder}>
          {t("agent.timeline.loadEarlier")}
        </Button>
      )}
      <TimelineList events={events} items={items} context={context} agentId={run.agentId} label={t("agent.timeline.runConversation", { number })} focusable={focusSequence !== null} />
    </>
  );
}
