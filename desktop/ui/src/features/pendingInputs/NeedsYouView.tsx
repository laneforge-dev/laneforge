import { ArrowUpRight, CheckCircle2 } from "lucide-react";
import { useEffect, useLayoutEffect, useMemo, useRef, useState } from "react";
import { Badge } from "@/components/ui/badge";
import { Page } from "@/components/shell/Page";
import { Topbar } from "@/components/shell/Topbar";
import { StatusDot } from "../../components/StatusDot";
import { formatRoute, laneRoute } from "../../router/route";
import { useStore } from "../../state/createStore";
import { decidedInputsStore, pendingInputsStore, refreshDecidedInputs } from "../../state/pendingInputs";
import { agentsStore, radarStore, repositoriesStore } from "../../state/stores";
import { laneTitle, laneTone } from "../repositories/laneModel";
import { useRepositoryLanes } from "../repositories/useRepositoryLanes";
import { AttentionSidebar, type AttentionFilter } from "./AttentionSidebar";
import { ConflictRequestCard } from "./ConflictRequestCard";
import { attentionPhrase, laneAttention, type LaneAttention } from "./laneAttention";
import { PendingInputCard } from "./PendingInputCard";
import { UnreadResponseCard } from "./UnreadResponseCard";
import { unreadResponses } from "./unreadResponses";
import { workspaceConflicts } from "./workspaceConflicts";

export function NeedsYouView() {
  const allInputs = useStore(pendingInputsStore);
  const agents = useStore(agentsStore);
  const radar = useStore(radarStore);
  const repositories = useStore(repositoriesStore);
  const decided = useStore(decidedInputsStore);
  const { bySession } = useRepositoryLanes();
  const [filter, setFilter] = useState<AttentionFilter>("all");
  const [now] = useState(() => Date.now());
  useEffect(() => {
    void refreshDecidedInputs().catch(() => undefined);
  }, []);

  const inputs = useMemo(() => allInputs.filter((input) => bySession.has(input.sessionId)), [allInputs, bySession]);
  const responses = useMemo(() => unreadResponses(agents).filter((session) => bySession.has(session.id)), [agents, bySession]);
  const conflicts = useMemo(() => workspaceConflicts(radar, repositories), [radar, repositories]);
  const shownInputs = filter === "all" || filter === "requests" ? inputs : [];
  const shownResponses = filter === "all" || filter === "responses" ? responses : [];
  const shownConflicts = filter === "all" || filter === "conflicts" ? conflicts : [];
  const lanes = useMemo(() => laneAttention(shownInputs, shownResponses, bySession), [shownInputs, shownResponses, bySession]);
  const shownDecided = useMemo(() => decided.filter((input) => bySession.has(input.sessionId)), [decided, bySession]);
  const total = inputs.length + responses.length + conflicts.length;
  const laneName = (sessionId: string) => {
    const lane = bySession.get(sessionId);
    return lane ? laneTitle(lane) : "Unknown lane";
  };
  const headings = useRef(new Map<string, HTMLHeadingElement>());
  const focusedInput = useRef<string | null>(null);
  const lastIds = useRef<string[]>([]);
  const emptyHeading = useRef<HTMLHeadingElement>(null);
  const orderedIds = lanes.flatMap((group) => group.inputs.map(({ id }) => id));

  useLayoutEffect(() => {
    const previousIndex = focusedInput.current === null ? -1 : lastIds.current.indexOf(focusedInput.current);
    if (previousIndex >= 0 && focusedInput.current && !headings.current.has(focusedInput.current)) {
      const nextId = orderedIds[Math.min(previousIndex, orderedIds.length - 1)];
      (headings.current.get(nextId) ?? emptyHeading.current)?.focus();
    }
    lastIds.current = orderedIds;
  }, [orderedIds.join(",")]);

  const laneGroup = (group: LaneAttention) => (
    <section
      key={group.key}
      aria-label={`Lane ${group.lane.name}`}
      className="grid min-w-0 grid-cols-[minmax(0,1fr)] gap-3"
      onBlur={(event) => {
        if (event.relatedTarget && !event.currentTarget.contains(event.relatedTarget)) {
          focusedInput.current = null;
        }
      }}
    >
      <header className="flex min-w-0 items-center gap-2">
        <StatusDot tone={laneTone(group.inputs.length > 0 ? "waiting" : "unread")} />
        <h2 className="min-w-0 text-[13px] [overflow-wrap:anywhere]">
          <a href={formatRoute(laneRoute(group.lane.repositoryId, group.lane.id))} className="inline-flex items-center gap-1 hover:text-brand-ink">
            {group.lane.name}
            <ArrowUpRight aria-hidden="true" className="size-3 shrink-0" />
          </a>
        </h2>
        <span className="min-w-0 truncate text-xs text-muted-foreground">
          {group.lane.repositoryName} · {attentionPhrase(group)}
        </span>
      </header>
      {group.inputs.length > 0 && (
        <ul aria-label={`Requests in ${group.lane.name}`} className="m-0 grid min-w-0 list-none grid-cols-[minmax(0,1fr)] gap-3.5 p-0">
          {group.inputs.map((input) => (
            <li
              key={input.id}
              onFocus={() => {
                focusedInput.current = input.id;
              }}
            >
              <PendingInputCard
                input={input}
                headingRef={(heading) => {
                  if (heading) {
                    headings.current.set(input.id, heading);
                  } else {
                    headings.current.delete(input.id);
                  }
                }}
              />
            </li>
          ))}
        </ul>
      )}
      {group.responses.length > 0 && (
        <ul aria-label={`Responses in ${group.lane.name}`} className="m-0 grid min-w-0 list-none grid-cols-[minmax(0,1fr)] gap-3.5 p-0">
          {group.responses.map((session) => (
            <li key={session.id}>
              <UnreadResponseCard session={session} lane={group.lane} />
            </li>
          ))}
        </ul>
      )}
    </section>
  );

  return (
    <section className="flex h-full min-w-0 flex-col">
      <Topbar
        title="Needs you"
        subtitle={
          total === 0
            ? "Nothing needs you"
            : `${total} ${total === 1 ? "item needs" : "items need"} you · decisions first`
        }
      >
        <Badge>Live</Badge>
      </Topbar>
      <Page>
        <div className="@container/needs-you">
          <div className="grid grid-cols-[minmax(0,1fr)_300px] items-start gap-4 @max-[880px]/needs-you:grid-cols-[minmax(0,1fr)]">
            <div className="grid min-w-0 grid-cols-[minmax(0,1fr)] gap-6">
              {lanes.length === 0 && shownConflicts.length === 0 ? (
                <div className="flex flex-col items-center gap-2 rounded-[var(--r-md)] border border-line bg-surface py-16 text-center">
                  <CheckCircle2 aria-hidden="true" className="mb-1 size-6 text-good" />
                  <h2 ref={emptyHeading} tabIndex={-1} className="text-sm">
                    You’re all caught up
                  </h2>
                  <p className="text-muted-foreground">Requests, finished responses and lane conflicts will appear here.</p>
                </div>
              ) : (
                <>
                  {lanes.map(laneGroup)}
                  {shownConflicts.length > 0 && (
                    <div className="grid min-w-0 grid-cols-[minmax(0,1fr)] gap-3.5">
                      {shownConflicts.map((conflict) => (
                        <ConflictRequestCard key={conflict.key} conflict={conflict} />
                      ))}
                    </div>
                  )}
                </>
              )}
            </div>
            <AttentionSidebar
              inputs={inputs}
              responses={responses.length}
              conflicts={conflicts.length}
              decided={shownDecided}
              laneName={laneName}
              filter={filter}
              onFilter={setFilter}
              now={now}
            />
          </div>
        </div>
      </Page>
    </section>
  );
}
