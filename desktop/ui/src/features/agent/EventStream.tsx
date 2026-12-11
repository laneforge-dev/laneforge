import { useEffect, useLayoutEffect, useMemo, useRef, useState, type ReactNode } from "react";
import type { AgentEvent, AgentVendor } from "../../api/types/agents";
import { LoadingOverlay } from "../../components/LoadingOverlay";
import { buildTimeline } from "./timeline/buildTimeline";
import { itemKeyForSequence } from "./timeline/itemKeyForSequence";
import type { LaneContext } from "./timeline/laneFiles";
import { TimelineList } from "./TimelineList";

interface EventStreamProps {
  events: AgentEvent[];
  context: LaneContext | null;
  loading: boolean;
  vendor?: AgentVendor;
  footer?: ReactNode;
  earlier?: ReactNode;
  focusSequence?: number | null;
  focusToken?: number;
  hasOlder?: boolean;
  onLoadOlder?: () => Promise<void>;
}

const FOLLOW_DISTANCE = 40;
const LOAD_OLDER_DISTANCE = 48;

export function EventStream({
  events,
  context,
  loading,
  vendor = "ClaudeCode",
  footer,
  earlier,
  focusSequence = null,
  focusToken = 0,
  hasOlder = false,
  onLoadOlder
}: EventStreamProps) {
  const items = useMemo(() => buildTimeline(events), [events]);
  const scroller = useRef<HTMLDivElement>(null);
  const content = useRef<HTMLDivElement>(null);
  const following = useRef(true);
  const armed = useRef(false);
  const anchor = useRef<{ height: number; top: number; first: string | undefined } | null>(null);
  const [loadingOlder, setLoadingOlder] = useState(false);
  const showEarlier = !hasOlder && Boolean(earlier);

  const loadOlder = (keepPosition: boolean) => {
    const element = scroller.current;
    if (!element || !onLoadOlder || !hasOlder || loadingOlder) {
      return;
    }

    anchor.current = keepPosition ? { height: element.scrollHeight, top: element.scrollTop, first: items[0]?.key } : null;
    setLoadingOlder(true);
    onLoadOlder()
      .catch(() => undefined)
      .finally(() => setLoadingOlder(false));
  };

  useLayoutEffect(() => {
    const element = scroller.current;
    if (!element) {
      return;
    }

    const pending = anchor.current;
    if (pending && (pending.first !== items[0]?.key || !loadingOlder)) {
      anchor.current = null;
      if (pending.first !== items[0]?.key) {
        element.scrollTop = pending.top + (element.scrollHeight - pending.height);
        return;
      }
    }

    if (following.current) {
      element.scrollTop = element.scrollHeight;
    }
    if (items.length > 0) {
      armed.current = true;
    }
  }, [items, footer, showEarlier, loadingOlder]);

  useEffect(() => {
    const element = scroller.current;
    if (armed.current && element && element.clientHeight > 0 && hasOlder && !loadingOlder && element.scrollHeight <= element.clientHeight + LOAD_OLDER_DISTANCE) {
      loadOlder(true);
    }
  }, [items, hasOlder, loadingOlder]);

  useEffect(() => {
    const element = scroller.current;
    const inner = content.current;
    if (!element || !inner || typeof ResizeObserver === "undefined") {
      return;
    }

    const observer = new ResizeObserver(() => {
      if (following.current && !anchor.current) {
        element.scrollTop = element.scrollHeight;
      }
    });
    observer.observe(inner);
    return () => observer.disconnect();
  }, []);

  const focused = useRef<string | null>(null);
  useEffect(() => {
    const request = `${focusSequence}:${focusToken}`;
    if (focusSequence === null || focused.current === request) {
      return;
    }

    const key = itemKeyForSequence(items, events, focusSequence);
    if (key === null) {
      if (hasOlder && (events[0]?.sequence ?? 0) > focusSequence) {
        following.current = false;
        loadOlder(false);
      }
      return;
    }

    const element = scroller.current?.querySelector<HTMLElement>(`[data-key="${key}"]`);
    if (element) {
      focused.current = request;
      following.current = false;
      element.scrollIntoView?.({ block: "start" });
    }
  }, [focusSequence, focusToken, items, events, hasOlder, loadingOlder]);

  return (
    <div
      ref={scroller}
      className="relative min-h-0 flex-1 overflow-x-hidden overflow-y-auto p-[clamp(20px,2.5vw,32px)] [overflow-anchor:none]"
      onScroll={(event) => {
        const element = event.currentTarget;
        following.current = element.scrollHeight - element.scrollTop - element.clientHeight <= FOLLOW_DISTANCE;
        if (armed.current && element.scrollTop <= LOAD_OLDER_DISTANCE) {
          loadOlder(true);
        }
      }}
    >
      <div ref={content}>
        {loadingOlder && (
          <p role="status" className="absolute inset-x-0 top-2 m-0 text-center text-xs text-muted-foreground">
            Loading earlier messages…
          </p>
        )}
        {showEarlier && earlier}
        {loading && items.length === 0 && <LoadingOverlay label="Loading the conversation…" />}
        {!loading && items.length === 0 && <p className="text-muted-foreground">No messages yet.</p>}
        <TimelineList events={events} items={items} context={context} vendor={vendor} focusable />
        {footer}
      </div>
    </div>
  );
}
