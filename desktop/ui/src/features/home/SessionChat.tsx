import { useAgentLabel } from "../../domain/agentCatalog/agentCatalogStore";
import { Check, X } from "lucide-react";
import { dateTimeFormat, t } from "@/i18n";
import { memo, useEffect, useRef, type ReactNode } from "react";
import { cn } from "@/lib/utils";
import { markdownToPlainText } from "../../lib/plainText";
import type { ChatEntry } from "../../domain/lanes/cockpitLanes";
import { PathText } from "../../components/PathText";
import { Callout } from "../../components/Callout";
import { EmptyState } from "../../components/EmptyState";
import { StatusIcon } from "../../components/StatusIcon";

interface SessionChatProps {
  entries: ChatEntry[];
  agentId: string;
  collapsed: boolean;
  scrollable: boolean;
  footer?: ReactNode;
  empty?: string;
  log?: boolean;
}

const clockOptions: Intl.DateTimeFormatOptions = { hour: "numeric", minute: "2-digit" };

function clock(iso: string): string {
  return iso ? dateTimeFormat(clockOptions).format(new Date(iso)) : "";
}

export const SessionChat = memo(function SessionChat({ entries, agentId, collapsed, scrollable, footer, empty = t("cockpit.chat.empty"), log = false }: SessionChatProps) {
  const agentLabel = useAgentLabel();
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
      tabIndex={scrollable ? 0 : undefined}
      aria-label={scrollable || log ? t("home.chat.label") : undefined}
      role={scrollable || log ? "log" : undefined}
      className={cn(
        "outline-none focus-ring-inset",
        "flex min-h-0 flex-col gap-1.5 p-4 text-[13px] leading-relaxed [scrollbar-gutter:stable]",
        collapsed ? "overflow-visible" : scrollable ? "overflow-y-auto overscroll-contain" : "overflow-y-hidden"
      )}
    >
      {shown.length === 0 && !footer && <EmptyState size="sm" title={empty} />}
      {shown.map((entry, index) => {
        switch (entry.kind) {
          case "user":
          case "agent": {
            const author = entry.kind === "user" ? t("cockpit.chat.you") : agentLabel(agentId);
            const previous = shown.slice(0, index).filter((candidate) => candidate.kind === "user" || candidate.kind === "agent").at(-1);
            const speaker = collapsed || previous?.kind !== entry.kind;
            return (
              <article
                key={entry.key}
                aria-label={entry.at ? t("cockpit.chat.authorAt", { author, time: clock(entry.at) }) : author}
                className={cn("grid flex-none gap-1", entry.kind === "user" ? "max-w-[75%] justify-items-end self-end" : "w-full max-w-[680px]", speaker && index > 0 && "mt-2")}
              >
                {speaker && <small className="block text-xs text-muted-foreground">{author}</small>}
                <p className={cn("line-clamp-6 whitespace-pre-wrap [overflow-wrap:anywhere]", entry.kind === "user" && "w-fit rounded-lg bg-raised px-2.5 py-1")}>{markdownToPlainText(entry.text)}</p>
              </article>
            );
          }
          case "tool":
            return (
              <div key={entry.key} className="flex min-h-6 max-w-[680px] flex-none items-center gap-2 text-muted-foreground">
                {entry.failed ? (
                  <StatusIcon tone="error" icon={X} aria-label={t("cockpit.chat.toolFailed")} />
                ) : (
                  <StatusIcon tone="success" icon={Check} aria-label={t("cockpit.chat.toolDone")} />
                )}
                <span className="flex-none text-text">{entry.title}</span>
                {entry.detail &&
                  (entry.path ? (
                    <small className="flex min-w-0 font-mono text-xs">
                      <PathText path={entry.detail} fullPath={entry.path} />
                    </small>
                  ) : (
                    <small className="min-w-0 truncate font-mono text-xs" title={entry.detail}>
                      {entry.detail}
                    </small>
                  ))}
              </div>
            );
          case "error":
            return (
              <Callout key={entry.key} tone="error" className="flex-none">
                {entry.text}
              </Callout>
            );
        }
      })}
      {footer}
    </div>
  );
});
