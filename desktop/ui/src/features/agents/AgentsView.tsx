import { useEffect, useMemo, useRef, useState } from "react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { cn } from "@/lib/utils";
import { groupAgents, noLimits } from "../../components/groupAgents";
import { RepoGroupToggle } from "../../components/RepoGroupToggle";
import { Segmented } from "../../components/Segmented";
import { Page } from "../../components/shell/Page";
import { Topbar } from "../../components/shell/Topbar";
import { useCollapsedGroups } from "../../components/useCollapsedGroups";
import { archiveAgent, stopAgent } from "../../state/actions";
import { useStore } from "../../state/createStore";
import { pendingInputsStore } from "../../state/pendingInputs";
import { agentsStore, radarStore, repositoriesStore, uiStore } from "../../state/stores";
import { AgentTableRow, agentGridClass } from "./AgentTableRow";
import { BulkBar } from "./BulkBar";
import { filterAgents, type KindFilter } from "./filterAgents";
import { laneBranch } from "./laneBranch";
import { pendingBySession, sessionState } from "./sessionState";

type Scope = Exclude<KindFilter, "all">;

function plural(count: number, word: string, many = `${word}s`): string {
  return `${count} ${count === 1 ? word : many}`;
}

export function AgentsView() {
  const agents = useStore(agentsStore);
  const repositories = useStore(repositoriesStore);
  const radar = useStore(radarStore);
  const inputs = useStore(pendingInputsStore);
  const [scope, setScope] = useState<Scope>(() =>
    Object.values(agentsStore.get()).some((session) => session.kind === "Managed") ? "managed" : "observed"
  );
  const [query, setQuery] = useState("");
  const [selected, setSelected] = useState<Set<string>>(new Set());
  const [now] = useState(() => Date.now());
  const selectAll = useRef<HTMLInputElement>(null);
  const all = useMemo(() => Object.values(agents), [agents]);
  const pending = useMemo(() => pendingBySession(inputs), [inputs]);
  const visible = useMemo(() => filterAgents(all, scope, query), [all, scope, query]);
  const groups = useMemo(() => groupAgents(visible, repositories, noLimits), [visible, repositories]);
  const { collapsed, toggle } = useCollapsedGroups("laneforge.agents.collapsedGroups");
  const counts = {
    managed: filterAgents(all, "managed", "").length,
    observed: filterAgents(all, "observed", "").length,
    archived: filterAgents(all, "archived", "").length
  };
  const repositoryCount = groupAgents(all, repositories, noLimits).length;
  const waiting = all.filter((session) => pending.has(session.id)).length;
  const visibleIds = visible.map((session) => session.id);
  const selectedVisible = visibleIds.filter((id) => selected.has(id));
  const openNewAgent = () => uiStore.set((current) => ({ ...current, newAgentOpen: true }));

  useEffect(() => {
    if (selectAll.current) {
      selectAll.current.indeterminate = selectedVisible.length > 0 && selectedVisible.length < visibleIds.length;
    }
  });

  const changeScope = (next: Scope) => {
    setScope(next);
    setSelected(new Set());
  };

  const changeQuery = (next: string) => {
    setQuery(next);
    setSelected(new Set());
  };

  const setOne = (id: string, value: boolean) =>
    setSelected((current) => {
      const next = new Set(current);
      if (value) {
        next.add(id);
      } else {
        next.delete(id);
      }
      return next;
    });

  const stoppable = selectedVisible.filter((id) => {
    const session = agents[id];
    return session?.kind === "Managed" && (session.status === "Running" || session.status === "Starting");
  });

  const archivable = selectedVisible.filter((id) => agents[id] && !agents[id].archivedAt);

  const archiveSelected = async () => {
    const results = await Promise.allSettled(archivable.map((id) => archiveAgent(id)));
    const failed = results.filter((result) => result.status === "rejected").length;
    if (failed > 0) {
      toast.error(`${plural(failed, "session")} could not be archived.`);
    } else {
      toast.success(`Archived ${plural(results.length, "session")}.`);
    }
    setSelected(new Set());
  };

  const stopSelected = async () => {
    const results = await Promise.allSettled(stoppable.map((id) => stopAgent(id)));
    const failed = results.filter((result) => result.status === "rejected").length;
    if (failed > 0) {
      toast.error(`${plural(failed, "session")} could not be stopped.`);
    } else {
      toast.success(`Stopped ${plural(results.length, "session")}.`);
    }
    setSelected(new Set());
  };

  return (
    <section className="flex h-full min-w-0 flex-col">
      <Topbar
        title="Agents"
        subtitle={`${plural(all.length, "session")} · ${plural(repositoryCount, "repository", "repositories")} · ${waiting} need you`}
      >
        <Button variant="default" onClick={openNewAgent}>
          New agent
        </Button>
      </Topbar>
      <Page>
        <div className="grid gap-5">
          <div className="flex flex-wrap items-center gap-3">
            <Segmented
              label="Session scope"
              value={scope}
              onChange={changeScope}
              className="mr-auto"
              options={[
                { value: "managed", label: `Managed ${counts.managed}` },
                { value: "observed", label: `Observed ${counts.observed}` },
                { value: "archived", label: `Archived ${counts.archived}` }
              ]}
            />
            <Input
              type="search"
              aria-label="Search sessions"
              placeholder="Search sessions"
              value={query}
              onChange={(event) => changeQuery(event.target.value)}
              className="min-h-9 w-auto min-w-[220px] bg-surface max-[780px]:min-w-0 max-[780px]:flex-[1_1_100%]"
            />
          </div>

          <div className="overflow-hidden rounded-[var(--r-md)] border border-line bg-surface">
            <div className={cn(agentGridClass, "text-[11px] text-muted-foreground")}>
              <label className="grid size-7 cursor-pointer place-items-center max-[780px]:size-11">
                <input
                  ref={selectAll}
                  type="checkbox"
                  aria-label="Select all visible sessions"
                  disabled={visibleIds.length === 0}
                  checked={visibleIds.length > 0 && selectedVisible.length === visibleIds.length}
                  onChange={(event) => setSelected(event.target.checked ? new Set(visibleIds) : new Set())}
                  className="accent-[var(--accent)]"
                />
              </label>
              <span aria-hidden="true" />
              <span aria-hidden="true">Session</span>
              <span aria-hidden="true" className="max-[780px]:hidden">Agent</span>
              <span aria-hidden="true" className="max-[780px]:hidden">Branch</span>
              <span aria-hidden="true" className="justify-self-end max-[780px]:hidden">Updated</span>
              <span aria-hidden="true" className="justify-self-end max-[780px]:hidden">Cost</span>
              <span aria-hidden="true" />
            </div>
            {groups.length === 0 ? (
              <p className="m-0 border-t border-line px-4 py-8 text-center text-muted-foreground">
                {all.length === 0
                  ? "No sessions yet. Start an agent to begin."
                  : query.trim()
                    ? "No sessions match your search."
                    : `No ${scope} sessions.`}
              </p>
            ) : (
              groups.map((group) => {
                const open = !collapsed.has(group.key);
                const rowsId = `agents-${group.key}`;
                return (
                  <section key={group.key} className="border-t border-line">
                    <RepoGroupToggle
                      band
                      name={group.name}
                      meta={plural(group.sessions.length, "session")}
                      expanded={open}
                      controls={rowsId}
                      onToggle={() => toggle(group.key)}
                    />
                    {open && (
                      <div id={rowsId}>
                        {group.sessions.map((session) => (
                          <AgentTableRow
                            key={session.id}
                            session={session}
                            state={sessionState(session, pending.get(session.id))}
                            branch={laneBranch(session, radar)}
                            now={now}
                            selected={selected.has(session.id)}
                            onSelect={(value) => setOne(session.id, value)}
                          />
                        ))}
                      </div>
                    )}
                  </section>
                );
              })
            )}
          </div>
        </div>
        {selectedVisible.length > 0 && (
          <BulkBar
            count={selectedVisible.length}
            canStop={stoppable.length > 0}
            canArchive={archivable.length > 0}
            onClear={() => setSelected(new Set())}
            onStop={() => void stopSelected()}
            onArchive={() => void archiveSelected()}
          />
        )}
      </Page>
    </section>
  );
}
