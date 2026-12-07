import { CheckCircle2 } from "lucide-react";
import { useEffect, useLayoutEffect, useMemo, useRef, useState } from "react";
import { Badge } from "@/components/ui/badge";
import { Page } from "@/components/shell/Page";
import { Topbar } from "@/components/shell/Topbar";
import { folderName, vendorLabel } from "../../lib/format";
import { useStore } from "../../state/createStore";
import { decidedInputsStore, pendingInputsStore, refreshDecidedInputs } from "../../state/pendingInputs";
import { agentsStore, radarStore, repositoriesStore } from "../../state/stores";
import { AttentionSidebar, type AttentionFilter } from "./AttentionSidebar";
import { ConflictRequestCard } from "./ConflictRequestCard";
import { PendingInputCard } from "./PendingInputCard";
import { UnreadResponseCard } from "./UnreadResponseCard";
import { unreadResponses } from "./unreadResponses";
import { workspaceConflicts } from "./workspaceConflicts";

export function NeedsYouView() {
  const inputs = useStore(pendingInputsStore);
  const agents = useStore(agentsStore);
  const radar = useStore(radarStore);
  const repositories = useStore(repositoriesStore);
  const decided = useStore(decidedInputsStore);
  const [filter, setFilter] = useState<AttentionFilter>("all");
  const [now] = useState(() => Date.now());
  useEffect(() => {
    void refreshDecidedInputs().catch(() => undefined);
  }, []);

  const conflicts = useMemo(() => workspaceConflicts(radar, repositories), [radar, repositories]);
  const responses = useMemo(() => unreadResponses(agents), [agents]);
  const shownInputs = filter === "all" || filter === "requests" ? inputs : [];
  const shownResponses = filter === "all" || filter === "responses" ? responses : [];
  const shownConflicts = filter === "all" || filter === "conflicts" ? conflicts : [];
  const total = inputs.length + responses.length + conflicts.length;
  const sessionName = (sessionId: string) => {
    const agent = agents[sessionId];
    return agent ? (agent.title ?? folderName(agent.cwd)) : "Unknown session";
  };
  const headings = useRef(new Map<string, HTMLHeadingElement>());
  const focusedInput = useRef<string | null>(null);
  const lastIds = useRef<string[]>([]);
  const emptyHeading = useRef<HTMLHeadingElement>(null);

  useLayoutEffect(() => {
    const ids = inputs.map(({ id }) => id);
    const previousIndex = focusedInput.current === null ? -1 : lastIds.current.indexOf(focusedInput.current);
    if (previousIndex >= 0 && focusedInput.current && !headings.current.has(focusedInput.current)) {
      const nextId = ids[Math.min(previousIndex, ids.length - 1)];
      (headings.current.get(nextId) ?? emptyHeading.current)?.focus();
    }
    lastIds.current = ids;
  }, [inputs]);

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
        <div className="grid grid-cols-[minmax(0,1fr)_300px] items-start gap-4 max-[780px]:grid-cols-1">
          <div className="grid gap-3.5">
            {shownInputs.length === 0 && shownResponses.length === 0 && shownConflicts.length === 0 ? (
              <div className="flex flex-col items-center gap-2 rounded-[var(--r-md)] border border-line bg-surface py-16 text-center">
                <CheckCircle2 aria-hidden="true" className="mb-1 size-6 text-good" />
                <h2 ref={emptyHeading} tabIndex={-1} className="text-sm">
                  You’re all caught up
                </h2>
                <p className="text-muted-foreground">Requests, finished responses and lane conflicts will appear here.</p>
              </div>
            ) : (
              <>
                {shownInputs.length > 0 && (
                  <ul
                    aria-label="Pending requests"
                    className="m-0 grid list-none gap-3.5 p-0"
                    onBlur={(event) => {
                      if (event.relatedTarget && !event.currentTarget.contains(event.relatedTarget)) {
                        focusedInput.current = null;
                      }
                    }}
                  >
                    {shownInputs.map((input) => {
                      const agent = agents[input.sessionId];
                      const name = agent ? `${agent.title ?? folderName(agent.cwd)} · ${vendorLabel(agent.vendor)}` : undefined;
                      return (
                        <li
                          key={input.id}
                          onFocus={() => {
                            focusedInput.current = input.id;
                          }}
                        >
                          <PendingInputCard
                            input={input}
                            sessionName={name}
                            headingRef={(heading) => {
                              if (heading) {
                                headings.current.set(input.id, heading);
                              } else {
                                headings.current.delete(input.id);
                              }
                            }}
                          />
                        </li>
                      );
                    })}
                  </ul>
                )}
                {shownResponses.length > 0 && (
                  <ul aria-label="Unread responses" className="m-0 grid list-none gap-3.5 p-0">
                    {shownResponses.map((session) => (
                      <li key={session.id}>
                        <UnreadResponseCard session={session} />
                      </li>
                    ))}
                  </ul>
                )}
                {shownConflicts.map((conflict) => (
                  <ConflictRequestCard key={conflict.key} conflict={conflict} />
                ))}
              </>
            )}
          </div>
          <AttentionSidebar
            inputs={inputs}
            responses={responses.length}
            conflicts={conflicts.length}
            decided={decided}
            sessionName={sessionName}
            filter={filter}
            onFilter={setFilter}
            now={now}
          />
        </div>
      </Page>
    </section>
  );
}
