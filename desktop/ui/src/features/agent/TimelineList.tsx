import { useMemo } from "react";
import { cn } from "@/lib/utils";
import type { AgentEvent, AgentVendor } from "../../api/types/agents";
import { vendorLabel } from "../../lib/format";
import { entrySide, type TimelineItem } from "./timeline/buildTimeline";
import type { LaneContext } from "./timeline/laneFiles";
import { TimelineEntry } from "./timeline/TimelineEntry";

interface TimelineListProps {
  events: AgentEvent[];
  items: TimelineItem[];
  context: LaneContext | null;
  vendor: AgentVendor;
  focusable?: boolean;
  label?: string;
}

function clock(iso: string | undefined): string {
  return iso ? new Date(iso).toLocaleTimeString("en-GB", { hour: "2-digit", minute: "2-digit" }) : "";
}

export function TimelineList({ events, items, context, vendor, focusable = false, label = "Conversation" }: TimelineListProps) {
  const times = useMemo(() => new Map(events.map((event) => [String(event.sequence), event.createdAt])), [events]);
  const agentName = vendorLabel(vendor).replace(" Code", "").toUpperCase();
  return (
    <ol className="m-0 flex min-w-0 list-none flex-col gap-3 p-0" aria-label={label}>
      {items.map((item) => {
        const side = entrySide(item);
        const time = clock(times.get(item.key));
        const meta = `${side === "user" ? "YOU" : agentName}${time ? ` · ${time}` : ""}`;
        return (
          <li
            key={item.key}
            data-key={focusable ? item.key : undefined}
            data-side={side}
            className={cn("flex min-w-0", side === "user" ? "justify-end" : "justify-start")}
          >
            <TimelineEntry item={item} context={context} meta={meta} />
          </li>
        );
      })}
    </ol>
  );
}
