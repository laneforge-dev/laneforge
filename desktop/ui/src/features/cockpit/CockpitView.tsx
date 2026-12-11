import { useEffect, useMemo, useRef, useState } from "react";
import { Button } from "@/components/ui/button";
import { RepoGroupToggle } from "../../components/RepoGroupToggle";
import { Page } from "../../components/shell/Page";
import { Topbar } from "../../components/shell/Topbar";
import { Badge } from "@/components/ui/badge";
import { useCollapsedGroups } from "../../components/useCollapsedGroups";
import { useStore } from "../../state/createStore";
import { openAgentEvents } from "../../state/actions";
import { pendingInputsStore } from "../../state/pendingInputs";
import { agentEventsStore } from "../../state/stores";
import { pendingBySession } from "../agents/sessionState";
import { currentRun, type LaneEntry } from "../repositories/laneModel";
import { openNewLane } from "../repositories/newLane";
import { useRepositoryLanes } from "../repositories/useRepositoryLanes";
import { AttentionStrip } from "./AttentionStrip";
import { cockpitGroups, cockpitLanes, laneKey } from "./cockpitLanes";
import { LaneCard } from "./LaneCard";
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
  const { groups: repositoryLanes, bySession, pending: pendingSessions } = useRepositoryLanes();
  const inputs = useStore(pendingInputsStore);
  const events = useStore(agentEventsStore);
  const now = useNow();
  const pending = useMemo(() => pendingBySession(inputs), [inputs]);
  const lanes = useMemo(() => cockpitLanes(repositoryLanes, pendingSessions), [repositoryLanes, pendingSessions]);
  const groups = useMemo(() => cockpitGroups(lanes), [lanes]);
  const ordered = useMemo(() => groups.flatMap((group) => group.lanes), [groups]);
  const runs = useMemo(() => new Map(ordered.map((lane) => [laneKey(lane), currentRun(lane, pendingSessions)])), [ordered, pendingSessions]);
  const laneInputs = useMemo(() => inputs.filter((input) => bySession.has(input.sessionId)), [inputs, bySession]);
  const { collapsed, toggle } = useCollapsedGroups("laneforge.cockpit.collapsedRepos");
  const [expanded, setExpanded] = useState<Set<string>>(new Set());
  const composerInputs = useRef(new Map<string, HTMLTextAreaElement>());
  const waiting = lanes.filter((lane) => lane.status === "waiting").length;
  const runIds = [...runs.values()].map((run) => run?.id ?? "").join(",");

  useEffect(() => {
    for (const id of runIds.split(",").filter(Boolean)) {
      void openAgentEvents(id, 400).catch(() => undefined);
    }
  }, [runIds]);

  const focusLane = (key: string) => {
    const group = groups.find((candidate) => candidate.lanes.some((lane) => laneKey(lane) === key));
    if (group && collapsed.has(group.key)) {
      toggle(group.key);
    }

    requestAnimationFrame(() => {
      const card = [...document.querySelectorAll<HTMLElement>("[data-lane-card]")].find((element) => element.dataset.laneCard === key);
      (composerInputs.current.get(key) ?? card)?.focus({ preventScroll: true });
      card?.scrollIntoView({ behavior: "smooth", block: "center" });
    });
  };

  const focusSession = (sessionId: string) => {
    const lane = bySession.get(sessionId);
    if (lane) {
      focusLane(laneKey(lane));
    }
  };

  const { setLastFocused } = useCockpitKeys(ordered.map(laneKey), focusLane);

  const toggleExpanded = (key: string) =>
    setExpanded((current) => {
      const next = new Set(current);
      if (!next.delete(key)) {
        next.add(key);
      }
      return next;
    });

  const card = (lane: LaneEntry) => {
    const key = laneKey(lane);
    const run = runs.get(key);
    return (
      <LaneCard
        key={key}
        lane={lane}
        run={run}
        index={ordered.indexOf(lane)}
        pending={run ? pending.get(run.id) : undefined}
        events={run ? (events[run.id] ?? []) : []}
        expanded={expanded.has(key)}
        onToggleExpanded={() => toggleExpanded(key)}
        onFocusCard={() => setLastFocused(ordered.indexOf(lane))}
        inputRef={(element) => {
          if (element) {
            composerInputs.current.set(key, element);
          } else {
            composerInputs.current.delete(key);
          }
        }}
      />
    );
  };

  return (
    <section className="flex h-full min-w-0 flex-col">
      <Topbar title="Cockpit" subtitle={`${lanes.length} active ${lanes.length === 1 ? "lane" : "lanes"} · ${waiting} waiting`}>
        <ShortcutsPopover />
        <Button variant="default" onClick={() => openNewLane(null)}>
          New lane…
        </Button>
      </Topbar>
      <Page wide>
        {laneInputs.length > 0 && <AttentionStrip inputs={laneInputs} lanes={bySession} now={now} onJump={focusSession} />}
        {groups.length === 0 ? (
          <div className="grid justify-items-start gap-3 rounded-[var(--r-md)] border border-line bg-surface p-6">
            <h3>No active lanes</h3>
            <p className="text-muted-foreground">Create a lane and start an agent to see its conversation here.</p>
            <Button variant="default" onClick={() => openNewLane(null)}>
              New lane…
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
                    meta={`${group.lanes.length} ${group.lanes.length === 1 ? "lane" : "lanes"}`}
                    expanded={open}
                    controls={gridId}
                    onToggle={() => toggle(group.key)}
                  >
                    {group.needsYou > 0 && <Badge className="ml-1">{group.needsYou} need you</Badge>}
                  </RepoGroupToggle>
                  {open && (
                    <div id={gridId} className="grid grid-cols-2 gap-4 max-[780px]:grid-cols-1">
                      {group.lanes.map(card)}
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
