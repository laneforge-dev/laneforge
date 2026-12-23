import { useAgentLabel } from "../../domain/agentCatalog/agentCatalogStore";
import { memo, useMemo, useRef } from "react";
import { dateTimeFormat, t } from "@/i18n";
import { cn } from "@/lib/utils";
import { Hint } from "@/components/Hint";
import type { AgentEvent } from "../../api/types/agents";
import type { TimelineItem } from "../../domain/timeline/buildTimeline";
import type { LaneContext } from "../../domain/timeline/laneFiles";
import { chatRows, rowItemKeys, type ChatRow, type PendingApprovals } from "./timeline/chatRows";
import { TimelineEntry } from "./timeline/TimelineEntry";
import { ToolCard } from "./timeline/tools/ToolCard";
import { ToolGroup } from "./timeline/ToolGroup";
import { FileChips } from "./timeline/FileChips";

interface TimelineListProps {
  events: AgentEvent[];
  items: TimelineItem[];
  context: LaneContext | null;
  agentId: string;
  focusable?: boolean;
  label?: string;
  pendingApprovals?: PendingApprovals | null;
}

const clockOptions: Intl.DateTimeFormatOptions = { hour: "2-digit", minute: "2-digit" };

function clock(iso: string | undefined): string {
  return iso ? dateTimeFormat(clockOptions).format(new Date(iso)) : "";
}

function sequenceOf(key: string): number {
  const sequence = Number(key);
  return Number.isFinite(sequence) ? sequence : Number.NEGATIVE_INFINITY;
}

function useArrivalBoundary(items: TimelineItem[]): number | null {
  const boundary = useRef<number | null>(null);
  if (boundary.current === null && items.length > 0) {
    boundary.current = Math.max(...items.map((item) => sequenceOf(item.key)));
  }

  return boundary.current;
}

function Speaker({ author, time, side }: { author: string; time: string; side: ChatRow["side"] }) {
  const label = (
    <small data-speaker="" className={cn("block text-xs text-muted-foreground", side === "user" && "text-right")}>
      {author}
    </small>
  );
  return time ? <Hint label={t("agent.timeline.meta", { author, time })}>{label}</Hint> : label;
}

function RowContent({ row, context }: { row: ChatRow; context: LaneContext | null }) {
  switch (row.kind) {
    case "item":
      return <TimelineEntry item={row.item} context={context} muted={row.muted} />;
    case "tool":
      return <ToolCard payload={row.entry.item} context={context} approval={row.entry.approval} />;
    case "tools":
      return <ToolGroup entries={row.entries} context={context} />;
    case "changes":
      return <FileChips paths={row.paths} context={context} media={row.media} />;
  }
}

export const TimelineList = memo(function TimelineList({ events, items, context, agentId, focusable = false, label, pendingApprovals = null }: TimelineListProps) {
  const agentLabel = useAgentLabel();
  const arrivedAfter = useArrivalBoundary(items);
  const times = useMemo(() => new Map(events.map((event) => [String(event.sequence), event.createdAt])), [events]);
  const rows = useMemo(() => chatRows(items, events, pendingApprovals), [items, events, pendingApprovals]);
  const agentName = agentLabel(agentId);
  return (
    <ol className="m-0 flex w-full min-w-0 list-none flex-col gap-2 p-0 text-[13px] leading-relaxed" aria-label={label ?? t("agent.timeline.conversation")}>
      {rows.map((row) => {
        const arrived = arrivedAfter !== null && sequenceOf(row.key) > arrivedAfter;
        return (
          <li
            key={row.key}
            data-key={focusable ? row.key : undefined}
            data-item-keys={focusable ? rowItemKeys(row).join(" ") : undefined}
            data-side={row.side}
            data-row={row.kind === "item" ? row.item.kind : row.kind}
            data-arrived={arrived ? "true" : undefined}
            className={cn(
              "flex min-w-0 flex-col gap-1",
              row.side === "user" ? "items-end" : "items-start",
              row.turnStart && "mt-4",
              arrived && (row.side === "user" ? "chat-enter-user" : "chat-enter-agent")
            )}
          >
            {row.speaker && <Speaker author={row.side === "user" ? t("agent.timeline.youMeta") : agentName} time={clock(times.get(row.key))} side={row.side} />}
            <RowContent row={row} context={context} />
          </li>
        );
      })}
    </ol>
  );
});
