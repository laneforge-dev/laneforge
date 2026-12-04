import { Check, X } from "lucide-react";
import { useEffect, useRef, type ReactNode } from "react";
import { cn } from "@/lib/utils";
import { vendorLabel } from "../../lib/format";
import type { AgentVendor } from "../../api/types/agents";
import type { ChatEntry } from "./cockpitSessions";

interface SessionChatProps {
  entries: ChatEntry[];
  vendor: AgentVendor;
  collapsed: boolean;
  scrollable: boolean;
  footer?: ReactNode;
}

function clock(iso: string): string {
  return iso ? new Date(iso).toLocaleTimeString("en-GB", { hour: "2-digit", minute: "2-digit" }) : "";
}

export function SessionChat({ entries, vendor, collapsed, scrollable, footer }: SessionChatProps) {
  const container = useRef<HTMLDivElement>(null);
  const shown = collapsed ? entries.filter((entry) => entry.kind === "user" || entry.kind === "agent").slice(-1) : entries;

  useEffect(() => {
    const element = container.current;
    if (element) {
      element.scrollTop = element.scrollHeight;
    }
  }, [shown.length, collapsed]);

  return (
    <div
      ref={container}
      className={cn(
        "flex min-h-0 flex-col gap-2 p-4 [scrollbar-gutter:stable]",
        collapsed ? "overflow-visible" : scrollable ? "overflow-y-auto overscroll-contain" : "overflow-y-hidden"
      )}
    >
      {shown.length === 0 && !footer && <p className="text-muted-foreground">No messages yet.</p>}
      {shown.map((entry) => {
        switch (entry.kind) {
          case "user":
          case "agent":
            return (
              <article
                key={entry.key}
                className={cn(
                  "w-[min(88%,760px)] flex-none rounded-sm border border-line bg-raised p-3",
                  entry.kind === "user" && "self-end bg-brand-soft"
                )}
              >
                <small className="mb-[3px] block text-muted-foreground">
                  {entry.kind === "user" ? "YOU" : vendorLabel(vendor).toUpperCase()}
                  {entry.at && ` · ${clock(entry.at)}`}
                </small>
                <p className="line-clamp-6 whitespace-pre-wrap [overflow-wrap:anywhere]">{entry.text}</p>
              </article>
            );
          case "tool":
            return (
              <div key={entry.key} className="grid flex-none grid-cols-[auto_minmax(0,1fr)] items-center gap-3 rounded-sm border border-line p-3">
                {entry.failed ? (
                  <X className="size-4 text-warn" aria-label="Failed" />
                ) : (
                  <Check className="size-4 text-good" aria-label="Done" />
                )}
                <div className="grid min-w-0 gap-1">
                  <strong className="truncate">{entry.title}</strong>
                  {entry.detail && <small className="truncate font-mono text-muted-foreground">{entry.detail}</small>}
                </div>
              </div>
            );
          case "error":
            return (
              <p key={entry.key} className="flex-none rounded-sm border border-warn bg-warn-soft p-3 text-warn">
                {entry.text}
              </p>
            );
        }
      })}
      {footer}
    </div>
  );
}
