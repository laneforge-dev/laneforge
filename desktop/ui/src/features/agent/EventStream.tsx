import { useScrollObstructionPadding } from "../../lib/useScrollObstructionPadding";
import { useDeferredValue, useEffect, useLayoutEffect, useMemo, useRef, useState, type ReactNode } from "react";
import { ArrowDown } from "lucide-react";
import type { AgentEvent, AgentSessionKind } from "../../api/types/agents";
import { t } from "@/i18n";
import { Presence } from "@/components/motion";
import { Button } from "@/components/ui/button";
import { motionDuration, prefersReducedMotion } from "@/lib/motion";
import { LoadingOverlay } from "../../components/LoadingOverlay";
import { EmptyState } from "../../components/EmptyState";
import { buildTimeline } from "../../domain/timeline/buildTimeline";
import { itemKeyForSequence, newestItemKey } from "./timeline/itemKeyForSequence";
import type { LaneContext } from "../../domain/timeline/laneFiles";
import { TimelineList } from "./TimelineList";
import type { PendingApprovals } from "./timeline/chatRows";

interface EventStreamProps {
  events: AgentEvent[];
  context: LaneContext | null;
  loading: boolean;
  agentId?: string;
  sessionKind?: AgentSessionKind;
  footer?: ReactNode;
  earlier?: ReactNode;
  focusSequence?: number | null;
  focusToken?: number;
  hasOlder?: boolean;
  onLoadOlder?: () => Promise<void>;
  pendingApprovals?: PendingApprovals | null;
}

const FOLLOW_DISTANCE = 40;
const LOAD_OLDER_DISTANCE = 48;
const SMOOTH_FOLLOW_LIMIT = motionDuration.slow * 3;

function isTypingInField(): boolean {
  const active = document.activeElement;
  return active instanceof HTMLElement && (active.isContentEditable || active.tagName === "TEXTAREA" || active.tagName === "INPUT");
}

const SCROLL_INTENT_LIMIT = 500;

const SCROLL_UP_KEYS = new Set(["ArrowUp", "PageUp", "Home"]);

function scrollBehavior(): ScrollBehavior {
  return prefersReducedMotion() ? "auto" : "smooth";
}

function distanceToEnd(element: HTMLElement): number {
  return element.scrollHeight - element.scrollTop - element.clientHeight;
}

export function EventStream({
  events: liveEvents,
  context,
  loading,
  agentId = "claude-code",
  sessionKind = "Managed",
  footer,
  earlier,
  focusSequence = null,
  focusToken = 0,
  hasOlder = false,
  onLoadOlder,
  pendingApprovals = null
}: EventStreamProps) {
  const deferredEvents = useDeferredValue(liveEvents);
  const events = deferredEvents[0]?.sequence === liveEvents[0]?.sequence && isTypingInField() ? deferredEvents : liveEvents;
  const items = useMemo(
    () => buildTimeline(events, context?.lane.worktreePath ?? null, { agentId, kind: sessionKind }),
    [events, context?.lane.worktreePath, agentId, sessionKind]
  );
  const latestKey = useMemo(() => newestItemKey(items), [items]);
  const scroller = useRef<HTMLDivElement>(null);
  const content = useRef<HTMLDivElement>(null);
  const following = useRef(true);
  const armed = useRef(false);
  const anchor = useRef<{ height: number; top: number; first: string | undefined } | null>(null);
  const lastRowKey = useRef<string | undefined>(undefined);
  const lastTop = useRef(0);
  const lastHeight = useRef(0);
  const scrollIntentAt = useRef(Number.NEGATIVE_INFINITY);
  const smoothFollow = useRef<ReturnType<typeof setTimeout> | null>(null);
  const [loadingOlder, setLoadingOlder] = useState(false);
  const [leftAt, setLeftAt] = useState<string | null>(null);
  const showEarlier = !hasOlder && Boolean(earlier);
  const showNewMessages = leftAt !== null && latestKey !== undefined && latestKey !== leftAt;

  const noteScrollIntent = () => {
    scrollIntentAt.current = performance.now();
  };

  const alignToEnd = (element: HTMLElement) => {
    element.scrollTop = element.scrollHeight;
    lastHeight.current = element.scrollHeight;
  };

  const endSmoothFollow = () => {
    if (smoothFollow.current === null) {
      return;
    }
    clearTimeout(smoothFollow.current);
    smoothFollow.current = null;
    const element = scroller.current;
    if (element && following.current && distanceToEnd(element) > 1) {
      alignToEnd(element);
    }
  };

  const scrollToEnd = (element: HTMLElement, smooth: boolean) => {
    if (!smooth || prefersReducedMotion() || typeof element.scrollTo !== "function") {
      alignToEnd(element);
      return;
    }
    if (smoothFollow.current !== null) {
      clearTimeout(smoothFollow.current);
    }
    smoothFollow.current = setTimeout(endSmoothFollow, SMOOTH_FOLLOW_LIMIT);
    element.scrollTo({ top: element.scrollHeight, behavior: "smooth" });
  };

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

    const arrived = armed.current && lastRowKey.current !== undefined && latestKey !== lastRowKey.current;
    lastRowKey.current = latestKey;
    const pending = anchor.current;
    if (pending && (pending.first !== items[0]?.key || !loadingOlder)) {
      anchor.current = null;
      if (pending.first !== items[0]?.key) {
        element.scrollTop = pending.top + (element.scrollHeight - pending.height);
        return;
      }
    }

    if (following.current && smoothFollow.current === null) {
      scrollToEnd(element, arrived);
    }
    if (items.length > 0) {
      armed.current = true;
    }
  }, [items, latestKey, footer, showEarlier, loadingOlder, pendingApprovals]);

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
      if (following.current && !anchor.current && smoothFollow.current === null) {
        alignToEnd(element);
      }
    });
    observer.observe(inner);
    observer.observe(element);
    return () => observer.disconnect();
  }, []);

  useEffect(
    () => () => {
      if (smoothFollow.current !== null) {
        clearTimeout(smoothFollow.current);
      }
    },
    []
  );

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

    const element = scroller.current?.querySelector<HTMLElement>(`[data-key="${key}"], [data-item-keys~="${key}"]`);
    if (element) {
      focused.current = request;
      following.current = false;
      element.scrollIntoView?.({ block: "start", behavior: scrollBehavior() });
    }
  }, [focusSequence, focusToken, items, events, hasOlder, loadingOlder]);

  useScrollObstructionPadding(scroller, `${Boolean(footer)}:${showNewMessages}`);

  const jumpToLatest = () => {
    const element = scroller.current;
    if (!element) {
      return;
    }
    following.current = true;
    setLeftAt(null);
    scrollToEnd(element, true);
  };

  return (
    <div
      ref={scroller}
      className="relative min-h-0 flex-1 overflow-x-hidden overflow-y-auto px-[clamp(16px,2.5vw,32px)] py-[clamp(20px,2.5vw,32px)] [overflow-anchor:none]"
      onWheel={noteScrollIntent}
      onTouchMove={noteScrollIntent}
      onPointerDown={(event) => {
        if (event.target === event.currentTarget) {
          noteScrollIntent();
        }
      }}
      onKeyDown={(event) => {
        if (SCROLL_UP_KEYS.has(event.key)) {
          noteScrollIntent();
        }
      }}
      onScroll={(event) => {
        const element = event.currentTarget;
        const distance = distanceToEnd(element);
        const resized = lastHeight.current > 0 && element.scrollHeight !== lastHeight.current;
        const clamped = element.scrollHeight < lastHeight.current;
        const shiftedByLayout = resized && performance.now() - scrollIntentAt.current > SCROLL_INTENT_LIMIT;
        const movedUp = !clamped && !shiftedByLayout && element.scrollTop < lastTop.current - 1;
        lastTop.current = element.scrollTop;
        lastHeight.current = element.scrollHeight;
        if (smoothFollow.current !== null) {
          if (movedUp) {
            clearTimeout(smoothFollow.current);
            smoothFollow.current = null;
            following.current = false;
          } else if (distance <= 1) {
            endSmoothFollow();
          }
        } else {
          following.current = distance <= FOLLOW_DISTANCE || (following.current && resized && !movedUp);
          if (following.current && distance > FOLLOW_DISTANCE) {
            alignToEnd(element);
          }
        }
        const nextLeftAt = following.current ? null : (leftAt ?? latestKey ?? null);
        if (nextLeftAt !== leftAt) {
          setLeftAt(nextLeftAt);
        }
        if (armed.current && element.scrollTop <= LOAD_OLDER_DISTANCE) {
          loadOlder(true);
        }
      }}
    >
      <div ref={content}>
        <Presence present={loadingOlder} asChild>
          <p role="status" className="absolute inset-x-0 top-2 m-0 text-center text-xs text-muted-foreground">
            {t("agent.timeline.loadingEarlier")}
          </p>
        </Presence>
        {showEarlier && earlier}
        {loading && items.length === 0 && <LoadingOverlay label={t("agent.timeline.loadingConversation")} />}
        {!loading && items.length === 0 && <EmptyState size="sm" title={t("agent.timeline.empty")} />}
        <TimelineList events={events} items={items} context={context} agentId={agentId} focusable pendingApprovals={pendingApprovals} />
        {footer}
      </div>
      <Presence present={showNewMessages} asChild>
        <div className="pointer-events-none sticky bottom-0 z-10 flex h-0 justify-center">
          <Button variant="outline" size="sm" data-scroll-obstruction="" onClick={jumpToLatest} className="pointer-events-auto absolute bottom-1 rounded-full bg-surface shadow-overlay">
            <ArrowDown aria-hidden="true" />
            {t("agent.timeline.newMessages")}
          </Button>
        </div>
      </Presence>
    </div>
  );
}
