import { ChevronRight } from "lucide-react";
import { useEffect, useState } from "react";
import { Button } from "@/components/ui/button";
import { Collapsible, CollapsibleContent, CollapsibleTrigger } from "@/components/ui/collapsible";
import { cn } from "@/lib/utils";
import { t } from "@/i18n";
import type { AgentSession } from "../../api/types/agents";
import { markAgentRead, openAgentEvents } from "../../state/actions";
import type { LaneContext } from "../../domain/timeline/laneFiles";
import { RunEntries } from "./RunEntries";
import { runLabel } from "./runLabel";
import { useAgentLabel } from "../../domain/agentCatalog/agentCatalogStore";

export function EarlierRun({ run, number, context, focused, focusSequence }: {
  run: AgentSession;
  number: number;
  context: LaneContext | null;
  focused: boolean;
  focusSequence: number | null;
}) {
  const [open, setOpen] = useState(focused);
  const agentLabel = useAgentLabel();
  const label = runLabel(run, number, agentLabel(run.agentId));
  useEffect(() => {
    if (focused) {
      setOpen(true);
      void openAgentEvents(run.id).catch(() => undefined);
      void markAgentRead(run.id).catch(() => undefined);
    }
  }, [focused, run.id]);
  const changeOpen = (next: boolean) => {
    if (next) void openAgentEvents(run.id).catch(() => undefined);
    setOpen(next);
  };

  return (
    <Collapsible asChild open={open} onOpenChange={changeOpen}>
      <section aria-label={t("agent.timeline.run", { number })}>
        <CollapsibleTrigger asChild>
          <Button variant="ghost" className="my-2 flex min-h-0 w-full items-center gap-3 rounded-md px-1 py-1 text-[11px] text-muted-foreground hover:text-text hover:shadow-none">
            <span className="h-px flex-1 bg-line" aria-hidden="true" />
            <ChevronRight className={cn("size-3.5 flex-none transition-[rotate] duration-base", open && "rotate-90")} strokeWidth={1.8} aria-hidden="true" />
            <span className="max-w-[70%] truncate">{label}</span>
            <span className="h-px flex-1 bg-line" aria-hidden="true" />
          </Button>
        </CollapsibleTrigger>
        <CollapsibleContent>
          <RunEntries run={run} number={number} context={context} focusSequence={focusSequence} />
        </CollapsibleContent>
      </section>
    </Collapsible>
  );
}
