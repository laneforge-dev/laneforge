import { useEffect, useMemo, useState } from "react";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import type { AgentEvent, AgentSession } from "../../api/types/agents";
import { isRunningAgent } from "../../domain/lanes/recentAgents";
import { withoutQueuedPrompts } from "../../domain/timeline/orderPrompts";
import { currentActivity, isReplyStopped, turnStartedAt } from "./agentActivity";

interface WorkingIndicatorProps {
  session: AgentSession;
  events: AgentEvent[];
}

export function elapsed(since: string, now: number): string {
  const seconds = Math.max(0, Math.floor((now - Date.parse(since)) / 1000));
  const hours = Math.floor(seconds / 3600);
  const minutes = Math.floor((seconds % 3600) / 60);
  const rest = String(seconds % 60).padStart(2, "0");
  return hours > 0 ? `${hours}:${String(minutes).padStart(2, "0")}:${rest}` : `${minutes}:${rest}`;
}

const leaveMs = 150;

export function WorkingIndicator({ session, events: sentEvents }: WorkingIndicatorProps) {
  const events = useMemo(() => withoutQueuedPrompts(sentEvents, session), [sentEvents, session]);
  const [now, setNow] = useState(() => Date.now());
  const working = isRunningAgent(session);
  const [shown, setShown] = useState(working);

  useEffect(() => {
    if (working) {
      setShown(true);
      return;
    }

    const timer = window.setTimeout(() => setShown(false), leaveMs);
    return () => window.clearTimeout(timer);
  }, [working]);

  useEffect(() => {
    if (!working) {
      return;
    }

    const timer = window.setInterval(() => setNow(Date.now()), 1000);
    return () => window.clearInterval(timer);
  }, [working]);

  if (isReplyStopped(events) || (!working && !shown)) {
    return null;
  }

  const activity = currentActivity(events);
  return (
    <div
      role="status"
      aria-live="polite"
      data-leaving={working ? undefined : ""}
      className={cn(
        "mt-2 flex w-full min-w-0 items-center gap-2 py-1 text-xs text-muted-foreground",
        working ? "animate-fade-in" : "animate-fade-out"
      )}
    >
      <span data-compact="" aria-hidden="true" className="status-pulse ml-0.5 block size-1.5 flex-none rounded-full bg-good" />
      <span className="text-shimmer">{t("agent.chat.working")}</span>
      {activity && (
        <>
          <span aria-hidden="true">·</span>
          <span className="min-w-0 truncate">{activity}</span>
        </>
      )}
      <span aria-hidden="true">·</span>
      <span className="flex-none tabular-nums">{elapsed(turnStartedAt(events, session), now)}</span>
    </div>
  );
}
