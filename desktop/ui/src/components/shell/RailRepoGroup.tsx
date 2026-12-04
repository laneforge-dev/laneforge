import { ChevronRight } from "lucide-react";
import { useId } from "react";
import { cn } from "@/lib/utils";
import type { AgentSession } from "../../api/types/agents";
import type { PendingInput } from "../../api/types/pendingInputs";
import type { Repository } from "../../api/types/repositories";
import { canToggleSessionArchive } from "../../features/agents/sessionArchive";
import { sessionState } from "../../features/agents/sessionState";
import type { RemovableLane } from "../../features/radar/RemoveLaneDialog";
import { RailItemMenu } from "./RailItemMenu";
import { navigate } from "../../router/useRoute";
import { Hint } from "../Hint";
import { StatusDot } from "../StatusDot";

interface RailRepoGroupProps {
  name: string;
  sessions: AgentSession[];
  pending: Map<string, PendingInput>;
  activeId: string | null;
  expanded: boolean;
  onToggle: () => void;
  repository?: Repository;
  laneFor: (session: AgentSession) => RemovableLane | null;
  onRemoveRepository: (repository: Repository) => void;
  onRemoveLane: (lane: RemovableLane) => void;
  onToggleArchiveSession: (session: AgentSession) => void;
}

export function RailRepoGroup({
  name,
  sessions,
  pending,
  activeId,
  expanded,
  onToggle,
  repository,
  laneFor,
  onRemoveRepository,
  onRemoveLane,
  onToggleArchiveSession
}: RailRepoGroupProps) {
  const id = useId();
  const needsYou = sessions.filter((session) => pending.has(session.id)).length;
  return (
    <div data-sidebar-group="" className="grid w-full min-w-0 max-w-full gap-0.5">
      <RailItemMenu
        label={name}
        items={repository ? [{ label: "Remove repository…", destructive: true, onSelect: () => onRemoveRepository(repository) }] : []}
      >
      <button
        type="button"
        data-sidebar-row=""
        data-sidebar-item=""
        aria-expanded={expanded}
        aria-controls={id}
        onClick={onToggle}
        className="grid min-h-7 w-full cursor-pointer grid-cols-[minmax(0,1fr)_auto_14px] items-center gap-1.5 rounded-[7px] px-[9px] text-left text-xs text-muted-foreground hover:bg-raised hover:text-text"
      >
        <span className="truncate">{name}</span>
        <span className={cn("text-[11px] tabular-nums", needsYou > 0 && "font-bold text-brand-ink")}>
          {sessions.length}
          <span className="sr-only">
            {" "}
            sessions{needsYou > 0 ? `, ${needsYou} need you` : ""}
          </span>
        </span>
        <ChevronRight
          className={cn("size-3.5 transition-[rotate] duration-150", expanded && "rotate-90")}
          strokeWidth={1.8}
          aria-hidden="true"
        />
      </button>
      </RailItemMenu>
      {expanded && (
        <div id={id} role="group" aria-label={name} className="mt-0.5 mb-1 ml-[13px] grid w-[calc(100%_-_13px)] min-w-0 max-w-[calc(100%_-_13px)] gap-0.5 border-l border-line pl-1.5">
          {sessions.map((session) => {
            const active = session.id === activeId;
            const title = session.title ?? "Untitled session";
            const lane = laneFor(session);
            const items = lane
              ? [{ label: "Remove lane…", destructive: true, onSelect: () => onRemoveLane(lane) }]
              : canToggleSessionArchive(session)
                ? [{ label: session.archivedAt ? "Unarchive session" : "Archive session", onSelect: () => onToggleArchiveSession(session) }]
                : [];
            return (
              <RailItemMenu
                key={session.id}
                label={title}
                items={items}
              >
              <Hint label={title} side="right">
                <button
                  type="button"
                  data-sidebar-row=""
                  data-sidebar-item=""
                  aria-current={active ? "page" : undefined}
                  onClick={() => navigate({ name: "agent", id: session.id })}
                  className={cn(
                    "relative flex min-h-7 w-full min-w-0 max-w-full cursor-pointer items-center gap-[9px] rounded-[7px] px-2 text-left text-xs text-muted-foreground hover:bg-raised hover:text-text",
                    active &&
                      "bg-raised text-text before:absolute before:-left-[30px] before:h-4 before:w-[3px] before:rounded-r-[3px] before:bg-brand"
                  )}
                >
                  <StatusDot tone={sessionState(session, pending.get(session.id)).tone} compact />
                  <span className="min-w-0 truncate">{title}</span>
                </button>
              </Hint>
              </RailItemMenu>
            );
          })}
        </div>
      )}
    </div>
  );
}
