import { useEffect, useMemo, useRef, useState } from "react";
import { useFlipList } from "@/lib/motion";
import { ChevronsDownUp, ChevronsUpDown } from "lucide-react";
import { Button } from "@/components/ui/button";
import { HeaderAction } from "../../../components/HeaderAction";
import { Collapsible, CollapsibleContent } from "@/components/ui/collapsible";
import { t } from "@/i18n";
import { EmptyState } from "../../../components/EmptyState";
import { RepoGroupToggle } from "../../../components/lanes/RepoGroupToggle";
import { NewLaneButton } from "../../../components/lanes/NewLaneButton";
import { Page } from "../../../components/shell/Page";
import { RepositoryHeaderActions } from "../RepositoryHeaderActions";
import { Topbar } from "../../../components/shell/Topbar";
import { pendingBySession } from "../../../domain/lanes/sessionState";
import { openNewLane } from "../../../domain/lanes/newLane";
import { pendingInputsStore } from "../../../domain/pendingInputs/pendingInputs";
import { shownWorkspaceRadar } from "../../../domain/radar/archivedLanes";
import { relativeTime } from "../../../lib/format";
import { navigate } from "../../../router/useRoute";
import { useStore } from "../../../state/createStore";
import { agentsStore, radarStore, repositoriesStore } from "../../../state/stores";
import { hasVisibleLanes, NoLanes, RadarRepositoryContent, RepoOverlapLine, repoLaneMeta, type RadarSection } from "./RadarRepositoryContent";
import { RadarFilterMenu } from "./RadarFilterMenu";
import { activeFilterCount, emptyRadarFilter, filterRadarRepo, laneAgentIds, type RadarFilter } from "./radarFilter";
import { useNow } from "../../../lib/useNow";
import { hiddenLanesStore, withoutHiddenLanes } from "../../../domain/lanes/hiddenLanes";
import { HeaderSubtitle } from "../HeaderSubtitle";
import type { OverlapPage } from "../../../router/route";
import { OverlapTab } from "../overlap/OverlapTab";

interface RadarViewProps {
  repositoryId: string | null;
  section?: RadarSection;
  overlapPage?: OverlapPage;
}

const radarClockMs = 30_000;

export function RadarView({ repositoryId, section, overlapPage = "overview" }: RadarViewProps) {
  const repositories = useStore(repositoriesStore);
  const hidden = useStore(hiddenLanesStore);
  const liveRadar = useStore(radarStore);
  const radar = useMemo(() => withoutHiddenLanes(liveRadar, hidden), [liveRadar, hidden]);
  const agents = useStore(agentsStore);
  const inputs = useStore(pendingInputsStore);
  const [closedRepos, setClosedRepos] = useState<Set<string>>(new Set());
  const now = useNow(radarClockMs);
  const [filter, setFilter] = useState<RadarFilter>(emptyRadarFilter);
  const flipRoot = useRef<HTMLDivElement>(null);
  useFlipList(flipRoot, filter, { staggerOnEnter: true });
  const pending = useMemo(() => pendingBySession(inputs), [inputs]);
  const scoped = useMemo(
    () => (repositoryId ? repositories.filter((repository) => repository.id === repositoryId) : repositories),
    [repositories, repositoryId]
  );
  const allRepos = useMemo(() => shownWorkspaceRadar(scoped, radar, Object.values(agents)), [scoped, radar, agents]);
  const repos = useMemo(() => allRepos.map((repo) => filterRadarRepo(repo, filter, pending)), [allRepos, filter, pending]);
  const agentIds = useMemo(() => laneAgentIds(allRepos), [allRepos]);
  const filtering = activeFilterCount(filter) > 0;
  const selected = repositoryId ? scoped[0] : undefined;
  const allOpen = closedRepos.size === 0;
  const totalLanes = repos.reduce((sum, repo) => sum + repo.lanes.filter((lane) => !lane.isMain).length, 0);
  const totalFiles = repos.reduce((sum, repo) => sum + repo.fileCount, 0);
  const latest = repos
    .map((repo) => repo.snapshot?.analyzedAt)
    .filter((value): value is string => Boolean(value))
    .sort()
    .at(-1);
  const updated = latest ? t("radar.header.updated", { time: relativeTime(latest, now) }) : "";

  useEffect(() => {
    setClosedRepos(new Set());
  }, [repositoryId]);

  const toggleRepo = (id: string) =>
    setClosedRepos((current) => {
      const next = new Set(current);
      if (!next.delete(id)) {
        next.add(id);
      }
      return next;
    });

  const toggleAll = () => {
    if (allOpen) {
      setClosedRepos(new Set(repos.map((repo) => repo.repository.id)));
    } else {
      setClosedRepos(new Set());
    }
  };

  const body = () => {
    if (repositoryId && !selected) {
      return (
        <EmptyState
          title={t("radar.notFound.title")}
          body={t("radar.notFound.body")}
          action={<Button onClick={() => navigate({ name: "repositories", repositoryId: null })}>{t("radar.notFound.action")}</Button>}
        />
      );
    }

    if (repos.length === 0) {
      return <EmptyState title={t("radar.empty.title")} body={t("radar.empty.body")} />;
    }

    return (
      <div ref={flipRoot} className="grid grid-cols-1 gap-5">
        {(selected || filtering || allRepos.some(hasVisibleLanes)) && (
        <div className="flex w-full flex-wrap items-center gap-3">
          <RadarFilterMenu filter={filter} agentIds={agentIds} onChange={setFilter} />
          <span className="flex-1" />
          {!selected && (
            <HeaderAction
              label={allOpen ? t("radar.collapseAll") : t("radar.expandAll")}
              icon={allOpen ? <ChevronsDownUp aria-hidden="true" /> : <ChevronsUpDown aria-hidden="true" />}
              onClick={toggleAll}
            />
          )}
          {selected && <NewLaneButton onClick={() => openNewLane(selected.id)} />}
        </div>
        )}
        {repos.map((repo) => {
          const id = repo.repository.id;
          const empty = !selected && !filtering && Boolean(repo.snapshot) && !repo.snapshot?.error && !hasVisibleLanes(repo);
          return (
            <Collapsible
              key={id}
              id={`radar-${id}`}
              open={selected ? true : !closedRepos.has(id)}
              onOpenChange={() => toggleRepo(id)}
              className="grid grid-cols-1 gap-3"
            >
              {!selected && (
                <div className="flex min-w-0 flex-wrap items-center gap-x-3">
                  <RepoGroupToggle name={repo.repository.name} meta={repoLaneMeta(repo)} />
                  <span className="ml-auto min-w-0">
                    <RepoOverlapLine repo={repo} />
                  </span>
                </div>
              )}
              {!empty && (
                <CollapsibleContent className="@container/radar grid grid-cols-1 gap-5">
                  <RadarRepositoryContent repo={repo} pending={pending} now={now} showHeader={Boolean(selected)} showName={section === undefined} filtering={filtering} />
                </CollapsibleContent>
              )}
            </Collapsible>
          );
        })}
      </div>
    );
  };

  const onlyRepo = repos[0];
  if (section === "overlap" && selected && allRepos[0]) {
    return <OverlapTab repo={allRepos[0]} page={overlapPage} />;
  }

  if (section === "lanes" && selected && !filtering && onlyRepo?.snapshot && !onlyRepo.snapshot.error && !hasVisibleLanes(onlyRepo)) {
    return (
      <div className="flex min-h-0 flex-1 flex-col overflow-y-auto">
        <NoLanes baseBranch={selected.baseBranch} />
      </div>
    );
  }

  if (section && selected) {
    return <Page>{body()}</Page>;
  }

  return (
    <section className="flex h-full min-w-0 flex-col">
      {repos.length === 0 && !repositoryId ? (
        <>
          <Topbar title={t("radar.header.title")} subtitle={<HeaderSubtitle text={t("radar.header.all", { repositories: 0, lanes: 0, files: 0, updated })} />}>
            <RepositoryHeaderActions addPrimary />
          </Topbar>
          <div className="flex min-h-0 flex-1">
            <EmptyState title={t("radar.empty.title")} body={t("radar.empty.body")} />
          </div>
        </>
      ) : selected ? (
        <Topbar
          title={selected.name}
          subtitle={
            <HeaderSubtitle text={t("radar.header.repository", { path: selected.path, branch: selected.baseBranch, lanes: totalLanes, updated })} />
          }
        >
          <NewLaneButton onClick={() => openNewLane(selected.id)} />
        </Topbar>
      ) : (
        <Topbar
          title={t("radar.header.title")}
          subtitle={<HeaderSubtitle text={t("radar.header.all", { repositories: repos.length, lanes: totalLanes, files: totalFiles, updated })} />}
        >
          <RepositoryHeaderActions />
          <NewLaneButton onClick={() => openNewLane(null)} />
        </Topbar>
      )}
      {(repos.length > 0 || repositoryId) && <Page>{body()}</Page>}
    </section>
  );
}
