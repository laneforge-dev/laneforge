import { useEffect, useMemo, useRef, useState, type ReactNode } from "react";
import { cn } from "@/lib/utils";
import type { AgentEvent, AgentVendor } from "../../api/types/agents";
import { LoadingOverlay } from "../../components/LoadingOverlay";
import { vendorLabel } from "../../lib/format";
import { buildTimeline, entrySide } from "./timeline/buildTimeline";
import { itemKeyForSequence } from "./timeline/itemKeyForSequence";
import type { LaneContext } from "./timeline/laneFiles";
import { TimelineEntry } from "./timeline/TimelineEntry";

const PAGE = 300;

interface EventStreamProps {
  events: AgentEvent[];
  context: LaneContext | null;
  loading: boolean;
  vendor?: AgentVendor;
  footer?: ReactNode;
  focusSequence?: number | null;
  focusToken?: number;
}

function clock(iso: string | undefined): string {
  return iso ? new Date(iso).toLocaleTimeString("en-GB", { hour: "2-digit", minute: "2-digit" }) : "";
}

export function EventStream({ events, context, loading, vendor = "ClaudeCode", footer, focusSequence = null, focusToken = 0 }: EventStreamProps) {
  const items = useMemo(() => buildTimeline(events), [events]);
  const times = useMemo(() => new Map(events.map((event) => [String(event.sequence), event.createdAt])), [events]);
  const [visibleCount, setVisibleCount] = useState(PAGE);
  const scroller = useRef<HTMLDivElement>(null);
  const pinned = useRef(true);
  const shown = items.slice(Math.max(0, items.length - visibleCount));
  const agentName = vendorLabel(vendor).replace(" Code", "").toUpperCase();

  useEffect(() => {
    const element = scroller.current;
    if (element && pinned.current) {
      element.scrollTop = element.scrollHeight;
    }
  }, [items.length, footer]);

  const focused = useRef<string | null>(null);
  useEffect(() => {
    const request = `${focusSequence}:${focusToken}`;
    if (focusSequence === null || focused.current === request) {
      return;
    }

    const key = itemKeyForSequence(items, events, focusSequence);
    const index = key === null ? -1 : items.findIndex((item) => item.key === key);
    if (index < 0) {
      return;
    }

    if (items.length - index > visibleCount) {
      setVisibleCount(items.length - index);
      return;
    }

    const element = scroller.current?.querySelector<HTMLElement>(`[data-key="${key}"]`);
    if (element) {
      focused.current = request;
      pinned.current = false;
      element.scrollIntoView?.({ block: "start" });
    }
  }, [focusSequence, focusToken, items, events, visibleCount]);

  return (
    <div
      ref={scroller}
      className="relative min-h-0 flex-1 overflow-x-hidden overflow-y-auto p-[clamp(20px,2.5vw,32px)]"
      onScroll={(event) => {
        const element = event.currentTarget;
        pinned.current = element.scrollHeight - element.scrollTop - element.clientHeight < 48;
      }}
    >
      {items.length > shown.length && (
        <button
          type="button"
          className="mx-auto mb-3 block cursor-pointer text-muted-foreground underline"
          onClick={() => setVisibleCount((count) => count + PAGE)}
        >
          Show {Math.min(PAGE, items.length - shown.length)} earlier entries
        </button>
      )}
      {loading && items.length === 0 && <LoadingOverlay label="Loading the conversation…" />}
      {!loading && items.length === 0 && <p className="text-muted-foreground">No messages yet.</p>}
      <ol className="m-0 flex min-w-0 list-none flex-col gap-3 p-0" aria-label="Conversation">
        {shown.map((item) => {
          const side = entrySide(item);
          const time = clock(times.get(item.key));
          const meta = `${side === "user" ? "YOU" : agentName}${time ? ` · ${time}` : ""}`;
          return (
            <li key={item.key} data-key={item.key} data-side={side} className={cn("flex min-w-0", side === "user" ? "justify-end" : "justify-start")}>
              <TimelineEntry item={item} context={context} meta={meta} />
            </li>
          );
        })}
      </ol>
      {footer}
    </div>
  );
}
