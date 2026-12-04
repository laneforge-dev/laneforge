import { useEffect, useMemo, useRef, useState } from "react";
import { Button } from "@/components/ui/button";
import { RepoGroupToggle } from "../../components/RepoGroupToggle";
import { Page } from "../../components/shell/Page";
import { Topbar } from "../../components/shell/Topbar";
import { Badge } from "@/components/ui/badge";
import { useCollapsedGroups } from "../../components/useCollapsedGroups";
import { useStore } from "../../state/createStore";
import { loadAgentEventTail } from "../../state/actions";
import { pendingInputsStore } from "../../state/pendingInputs";
import { agentEventsStore, agentsStore, repositoriesStore, uiStore } from "../../state/stores";
import { pendingBySession } from "../agents/sessionState";
import { AttentionStrip } from "./AttentionStrip";
import { cockpitGroups, cockpitSessions } from "./cockpitSessions";
import { SessionCard } from "./SessionCard";
import { ShortcutsPopover } from "./ShortcutsPopover";
import { useCockpitKeys } from "./useCockpitKeys";

const clockTick = 30_000;

function useNow(): number {
  const [now, setNow] = useState(() => Date.now());
  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), clockTick);
    return () => window.clearInterval(timer);
  }, []);
  return now;
}

export function CockpitView() {
  const agents = useStore(agentsStore);
  const repositories = useStore(repositoriesStore);
  const inputs = useStore(pendingInputsStore);
  const events = useStore(agentEventsStore);
  const now = useNow();
  const pending = useMemo(() => pendingBySession(inputs), [inputs]);
  const sessions = useMemo(() => cockpitSessions(Object.values(agents), pending), [agents, pending]);
  const groups = useMemo(() => cockpitGroups(sessions, repositories, pending), [sessions, repositories, pending]);
  const ordered = useMemo(() => groups.flatMap((group) => group.sessions), [groups]);
  const { collapsed, toggle } = useCollapsedGroups("laneforge.cockpit.collapsedRepos");
  const [expanded, setExpanded] = useState<Set<string>>(new Set());
  const composerInputs = useRef(new Map<string, HTMLTextAreaElement>());
  const waiting = sessions.filter((session) => pending.has(session.id)).length;
  const sessionIds = ordered.map((session) => session.id).join(",");

  useEffect(() => {
    for (const id of sessionIds.split(",").filter(Boolean)) {
      void loadAgentEventTail(id, 400).catch(() => undefined);
    }
  }, [sessionIds]);

  const focusSession = (id: string) => {
    const group = groups.find((candidate) => candidate.sessions.some((session) => session.id === id));
    if (group && collapsed.has(group.key)) {
      toggle(group.key);
    }

    requestAnimationFrame(() => {
      const card = document.querySelector<HTMLElement>(`[data-session-card="${id}"]`);
      (composerInputs.current.get(id) ?? card)?.focus({ preventScroll: true });
      card?.scrollIntoView({ behavior: "smooth", block: "center" });
    });
  };

  const { setLastFocused } = useCockpitKeys(ordered, focusSession);

  const toggleExpanded = (id: string) =>
    setExpanded((current) => {
      const next = new Set(current);
      if (!next.delete(id)) {
        next.add(id);
      }
      return next;
    });

  const openNewAgent = () => uiStore.set((current) => ({ ...current, newAgentOpen: true }));

  return (
    <section className="flex h-full min-w-0 flex-col">
      <Topbar title="Cockpit" subtitle={`${sessions.length} active · ${waiting} waiting`}>
        <ShortcutsPopover />
        <Button variant="default" onClick={openNewAgent}>
          New agent
        </Button>
      </Topbar>
      <Page wide>
        {inputs.length > 0 && <AttentionStrip inputs={inputs} now={now} onJump={focusSession} />}
        {groups.length === 0 ? (
          <div className="grid justify-items-start gap-3 rounded-[var(--r-md)] border border-line bg-surface p-6">
            <h3>No active sessions</h3>
            <p className="text-muted-foreground">Start an agent to see its conversation here.</p>
            <Button variant="default" onClick={openNewAgent}>
              New agent
            </Button>
          </div>
        ) : (
          <div className="grid gap-6">
            {groups.map((group) => {
              const open = !collapsed.has(group.key);
              const gridId = `cockpit-${group.key}`;
              return (
                <section key={group.key} className="grid gap-3">
                  <RepoGroupToggle
                    name={group.name}
                    meta={`${group.sessions.length} ${group.sessions.length === 1 ? "session" : "sessions"}`}
                    expanded={open}
                    controls={gridId}
                    onToggle={() => toggle(group.key)}
                  >
                    {group.needsYou > 0 && <Badge className="ml-1">{group.needsYou} need you</Badge>}
                  </RepoGroupToggle>
                  {open && (
                    <div id={gridId} className="grid grid-cols-2 items-start gap-4 max-[780px]:grid-cols-1">
                      {group.sessions.map((session) => (
                        <SessionCard
                          key={session.id}
                          session={session}
                          index={ordered.indexOf(session)}
                          repositoryName={group.name}
                          pending={pending.get(session.id)}
                          events={events[session.id] ?? []}
                          expanded={expanded.has(session.id)}
                          onToggleExpanded={() => toggleExpanded(session.id)}
                          onFocusCard={() => setLastFocused(ordered.indexOf(session))}
                          inputRef={(element) => {
                            if (element) {
                              composerInputs.current.set(session.id, element);
                            } else {
                              composerInputs.current.delete(session.id);
                            }
                          }}
                        />
                      ))}
                    </div>
                  )}
                </section>
              );
            })}
          </div>
        )}
      </Page>
    </section>
  );
}
