import { useEffect, useState } from "react";
import type { AgentEvent, AgentSession } from "../../api/types/agents";
import { currentActivity, isWorking, turnStartedAt } from "./agentActivity";

interface WorkingIndicatorProps {
  session: AgentSession;
  events: AgentEvent[];
}

function elapsed(since: string, now: number): string {
  const seconds = Math.max(0, Math.floor((now - Date.parse(since)) / 1000));
  return `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, "0")}`;
}

export function WorkingIndicator({ session, events }: WorkingIndicatorProps) {
  const [now, setNow] = useState(() => Date.now());
  const working = isWorking(session);

  useEffect(() => {
    if (!working) {
      return;
    }

    const timer = window.setInterval(() => setNow(Date.now()), 1000);
    return () => window.clearInterval(timer);
  }, [working]);

  if (!working) {
    return null;
  }

  return (
    <div role="status" aria-live="polite" className="flex items-center gap-2 px-1 py-2 text-xs text-muted-foreground">
      <span className="size-1.5 shrink-0 animate-pulse rounded-full bg-foreground motion-reduce:animate-none" aria-hidden="true" />
      <span className="text-foreground">Working…</span>
      <span className="font-mono tabular-nums">{elapsed(turnStartedAt(events, session), now)}</span>
      <span aria-hidden="true">·</span>
      <span className="truncate font-mono">{currentActivity(events)}</span>
    </div>
  );
}
