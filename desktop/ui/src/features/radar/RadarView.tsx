import { useEffect, useMemo, useState } from "react";
import { Button } from "@/components/ui/button";
import { RepoGroupToggle } from "../../components/RepoGroupToggle";
import { RiskTag } from "../../components/RiskTag";
import { Segmented } from "../../components/Segmented";
import { Page } from "../../components/shell/Page";
import { Topbar } from "../../components/shell/Topbar";
import { relativeTime } from "../../lib/format";
import { useStore } from "../../state/createStore";
import { pendingInputsStore } from "../../state/pendingInputs";
import { agentsStore, radarStore, repositoriesStore } from "../../state/stores";
import { pendingBySession } from "../agents/sessionState";
import { RadarConflictItem } from "./RadarConflictItem";
import { RadarLaneMap } from "./RadarLaneMap";
import { RadarLaneTable } from "./RadarLaneTable";
import { buildWorkspaceRadar } from "./workspaceRadar";
import { LanePrompt } from "../repositories/LanePrompt";
import { openNewLane, startLaneFromPrompt } from "../repositories/newLane";

interface RadarViewProps {
  repositoryId: string | null;
}

type RadarLayout = "map" | "list";

function plural(count: number, word: string): string {
  return `${count} ${word}${count === 1 ? "" : "s"}`;
}

export function RadarView({ repositoryId }: RadarViewProps) {
  const repositories = useStore(repositoriesStore);
  const radar = useStore(radarStore);
  const agents = useStore(agentsStore);
  const inputs = useStore(pendingInputsStore);
  const [layout, setLayout] = useState<RadarLayout>("map");
  const [closedRepos, setClosedRepos] = useState<Set<string>>(new Set());
  const [openConflicts, setOpenConflicts] = useState<Set<string>>(new Set());
  const [now] = useState(() => Date.now());
  const pending = useMemo(() => pendingBySession(inputs), [inputs]);
  const scoped = useMemo(
    () => (repositoryId ? repositories.filter((repository) => repository.id === repositoryId) : repositories),
    [repositories, repositoryId]
  );
  const repos = useMemo(() => buildWorkspaceRadar(scoped, radar, Object.values(agents)), [scoped, radar, agents]);
  const selected = repositoryId ? scoped[0] : undefined;
  const conflictKeys = repos.flatMap((repo) => repo.conflicts.map((conflict) => `${repo.repository.id}:${conflict.key}`));
  const allOpen = closedRepos.size === 0 && conflictKeys.every((key) => openConflicts.has(key));
  const totalLanes = repos.reduce((sum, repo) => sum + repo.lanes.filter((lane) => !lane.isMain).length, 0);
  const totalFiles = repos.reduce((sum, repo) => sum + repo.fileCount, 0);
  const highRisk = repos.reduce((sum, repo) => sum + repo.conflicts.filter((conflict) => conflict.risk === "high").length, 0);
  const lowRisk = conflictKeys.length - highRisk;
  const clearLanes = repos.reduce((sum, repo) => sum + repo.lanes.filter((lane) => !lane.isMain && lane.overlapsWith.length === 0).length, 0);
  const latest = repos
    .map((repo) => repo.snapshot?.analyzedAt)
    .filter((value): value is string => Boolean(value))
    .sort()
    .at(-1);

  useEffect(() => {
    setClosedRepos(
      repos.length < 2
        ? new Set()
        : new Set(repos.filter((repo) => repo.conflicts.length === 0 && repo.repository.id !== repositoryId).map((repo) => repo.repository.id))
    );
    setOpenConflicts(new Set());
  }, [repositoryId, repos.length]);

  const toggleRepo = (id: string) =>
    setClosedRepos((current) => {
      const next = new Set(current);
      if (!next.delete(id)) {
        next.add(id);
      }
      return next;
    });

  const setConflict = (key: string, open: boolean) =>
    setOpenConflicts((current) => {
      const next = new Set(current);
      if (open) {
        next.add(key);
      } else {
        next.delete(key);
      }
      return next;
    });

  const toggleAll = () => {
    if (allOpen) {
      setClosedRepos(new Set(repos.map((repo) => repo.repository.id)));
      setOpenConflicts(new Set());
    } else {
      setClosedRepos(new Set());
      setOpenConflicts(new Set(conflictKeys));
    }
  };

  return (
    <section className="flex h-full min-w-0 flex-col">
      {selected ? (
        <Topbar
          title={selected.name}
          subtitle={`${selected.path} · based on ${selected.baseBranch} · ${plural(totalLanes, "lane")}${latest ? ` · updated ${relativeTime(latest)}` : ""}`}
        >
          <Button variant="default" onClick={() => openNewLane(selected.id)}>
            New lane…
          </Button>
        </Topbar>
      ) : (
        <Topbar
          title="Repositories"
          subtitle={`${plural(repos.length, "repository").replace("repositorys", "repositories")} · ${plural(totalLanes, "lane")} · ${plural(totalFiles, "changed file")}${latest ? ` · updated ${relativeTime(latest)}` : ""}`}
        />
      )}
      <Page>
        {repositoryId && !selected ? (
          <div className="rounded-[var(--r-md)] border border-line bg-surface p-6">
            <h3>Repository not found</h3>
            <p className="mt-1 text-muted-foreground">It may have been removed from Laneforge.</p>
          </div>
        ) : repos.length === 0 ? (
          <div className="rounded-[var(--r-md)] border border-line bg-surface p-6">
            <h3>No repositories yet</h3>
            <p className="mt-1 text-muted-foreground">Add a repository in Settings to see its lanes and overlaps.</p>
          </div>
        ) : (
          <div className="grid grid-cols-1 gap-5">
            {selected && (
              <LanePrompt
                key={selected.id}
                id="start-lane-prompt"
                label="Start a lane…"
                placeholder={`Describe the task. Laneforge creates a lane from ${selected.baseBranch} and starts an agent in it.`}
                submitLabel="Start lane"
                busyLabel="Starting…"
                extra={(prompt) => (
                  <Button type="button" variant="ghost" size="sm" className="mr-auto" onClick={() => openNewLane(selected.id, prompt.trim() || undefined)}>
                    More options…
                  </Button>
                )}
                onSubmit={async (prompt) => {
                  await startLaneFromPrompt(selected.id, prompt);
                }}
              />
            )}
            <div className="flex flex-wrap items-center gap-3">
              <div className="mr-auto flex flex-wrap gap-2" aria-label="Overlap summary">
                <span className="inline-flex items-center gap-2 rounded-full border border-line bg-surface px-3 py-2 text-xs">
                  <i className="size-2 rounded-full bg-warn" aria-hidden="true" />
                  {highRisk} high risk
                </span>
                <span className="inline-flex items-center gap-2 rounded-full border border-line bg-surface px-3 py-2 text-xs">
                  <i className="size-2 rounded-full bg-brand" aria-hidden="true" />
                  {lowRisk} low risk
                </span>
                <span className="inline-flex items-center gap-2 rounded-full border border-line bg-surface px-3 py-2 text-xs">
                  <i className="size-2 rounded-full bg-good" aria-hidden="true" />
                  {plural(clearLanes, "lane")} clear
                </span>
              </div>
              {!selected && (
                <Button variant="ghost" onClick={toggleAll}>
                  {allOpen ? "Collapse all" : "Expand all"}
                </Button>
              )}
              <Segmented
                label="Lanes view"
                value={layout}
                onChange={setLayout}
                options={[
                  { value: "map", label: "Map" },
                  { value: "list", label: "List" }
                ]}
              />
            </div>

            {repos.map((repo) => {
              const id = repo.repository.id;
              const open = !closedRepos.has(id);
              const lanes = repo.lanes.filter((lane) => !lane.isMain || lane.fileCount > 0);
              const agentLanes = lanes.filter((lane) => !lane.isMain).length;
              return (
                <section key={id} id={`radar-${id}`} className="grid grid-cols-1 gap-3">
                  {!selected && (
                  <RepoGroupToggle
                    name={repo.repository.name}
                    meta={`${plural(agentLanes, "lane")} · ${plural(repo.fileCount, "file")}`}
                    expanded={open}
                    controls={`radar-body-${id}`}
                    onToggle={() => toggleRepo(id)}
                  >
                    <RiskTag
                      level={repo.conflicts.length === 0 ? "clear" : repo.conflicts.some((conflict) => conflict.risk === "high") ? "high" : "low"}
                      className="ml-1"
                    >
                      {repo.conflicts.length > 0 ? plural(repo.conflicts.length, "conflict") : "Clear"}
                    </RiskTag>
                  </RepoGroupToggle>
                  )}
                  {open && (
                    <div id={`radar-body-${id}`} className="@container/radar grid grid-cols-1 gap-3">
                      {repo.snapshot?.error && <p className="text-warn">{repo.snapshot.error.text}</p>}
                      {repo.conflicts.map((conflict) => {
                        const key = `${id}:${conflict.key}`;
                        return (
                          <RadarConflictItem
                            key={key}
                            repositoryId={id}
                            conflict={conflict}
                            open={openConflicts.has(key)}
                            onToggle={(value) => setConflict(key, value)}
                          />
                        );
                      })}
                      {lanes.length === 0 ? (
                        <p className="rounded-[var(--r-md)] border border-line bg-surface p-4 text-muted-foreground">
                          No lanes yet. Start one to see its changes against {repo.repository.baseBranch} here.
                        </p>
                      ) : layout === "map" ? (
                        <RadarLaneMap repositoryId={id} baseBranch={repo.snapshot?.baseBranch ?? repo.repository.baseBranch} lanes={lanes} pending={pending} />
                      ) : (
                        <RadarLaneTable repositoryId={id} lanes={lanes} pending={pending} now={now} />
                      )}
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
