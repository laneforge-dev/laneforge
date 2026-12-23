import { useMemo } from "react";
import { t, type MessageKey } from "@/i18n";
import { PageHeader, TabbedPage } from "../../components/shell/TabbedPage";
import { shownWorkspaceRadar } from "../../domain/radar/archivedLanes";
import { buildOverlapReport } from "../../domain/radar/overlapReport";
import { relativeTime, shortPath } from "../../lib/format";
import { useNow } from "../../lib/useNow";
import type { OverlapPage, RepositoryTab } from "../../router/route";
import { navigate } from "../../router/useRoute";
import { useStore } from "../../state/createStore";
import { agentsStore, radarStore, repositoriesStore } from "../../state/stores";
import { useLanePanes } from "./lanePanes";
import { RadarView } from "./lanes/RadarView";
import { hiddenLanesStore, withoutHiddenLanes } from "../../domain/lanes/hiddenLanes";
import { RepositorySettingsTab } from "./RepositorySettingsTab";
import { RepositoryUsageTab } from "./RepositoryUsageTab";
import { HeaderSubtitle } from "./HeaderSubtitle";
import { useRepositoryLanes } from "../../domain/lanes/useRepositoryLanes";
import { RepositoryActionsMenu } from "./repositoryActions";
import { Hint } from "../../components/Hint";

interface RepositoryPageProps {
  repositoryId: string;
  tab: RepositoryTab;
  overlapPage?: OverlapPage;
}

function selectTab(repositoryId: string, tab: RepositoryTab) {
  navigate(tab === "lanes" ? { name: "repositories", repositoryId } : { name: "repositories", repositoryId, tab });
}

const tabLabels: Record<RepositoryTab, MessageKey> = {
  lanes: "repositories.page.tab.lanes",
  tasks: "repositories.page.tab.tasks",
  overlap: "repositories.page.tab.overlap",
  usage: "repositories.page.tab.usage",
  settings: "repositories.page.tab.settings"
};

function TabLabel({ label, count, hint }: { label: string; count?: number; hint?: string }) {
  const badge = count !== undefined && <span data-tab-count="" className="text-muted-foreground tabular-nums">{count}</span>;
  return (
    <>
      {label}
      {badge && hint ? <Hint label={hint}>{badge}</Hint> : badge}
    </>
  );
}

export function RepositoryPage({ repositoryId, tab, overlapPage = "overview" }: RepositoryPageProps) {
  const { Tasks } = useLanePanes();
  const repositories = useStore(repositoriesStore);
  const hidden = useStore(hiddenLanesStore);
  const liveRadar = useStore(radarStore);
  const radar = useMemo(() => withoutHiddenLanes(liveRadar, hidden), [liveRadar, hidden]);
  const agents = useStore(agentsStore);
  const repository = repositories.find((candidate) => candidate.id === repositoryId);
  const lanes = useRepositoryLanes().groups.find((group) => group.repository.id === repositoryId);
  const now = useNow(30_000);
  const model = useMemo(() => (repository ? shownWorkspaceRadar([repository], radar, Object.values(agents))[0] : undefined), [repository, radar, agents]);

  if (!repository) {
    return <RadarView repositoryId={repositoryId} />;
  }

  const laneCount = model?.lanes.filter((lane) => !lane.isMain).length ?? 0;
  const overlapReport = model ? buildOverlapReport(model) : null;
  const overlapCount = overlapReport ? overlapReport.conflicts.length + overlapReport.shared.length : 0;
  const analyzedAt = model?.snapshot?.analyzedAt;
  const updated = analyzedAt ? t("radar.header.updated", { time: relativeTime(analyzedAt, now) }) : "";

  return (
    <TabbedPage<RepositoryTab>
      title={repository.name}
      label={t("repositories.page.label", { repository: repository.name })}
      tabsLabel={t("repositories.page.tabs")}
      value={tab}
      onChange={(next) => selectTab(repository.id, next)}
      tabs={[
        { value: "lanes", label: <TabLabel label={t(tabLabels.lanes)} count={laneCount} hint={t("repositories.page.lanesHint", { count: laneCount })} /> },
        { value: "tasks", label: <TabLabel label={t(tabLabels.tasks)} /> },
        {
          value: "overlap",
          label: <TabLabel label={t(tabLabels.overlap)} count={overlapCount} hint={t("repositories.page.overlapHint", { count: overlapCount, conflicts: overlapReport?.conflicts.length ?? 0 })} />
        },
        { value: "usage", label: <TabLabel label={t(tabLabels.usage)} /> },
        { value: "settings", label: <TabLabel label={t(tabLabels.settings)} /> }
      ]}
      panelLabel={t(tabLabels[tab])}
    >
      <PageHeader subtitle={<HeaderSubtitle
            text={t("repositories.page.subtitle", { path: shortPath(repository.path), branch: repository.baseBranch, updated })}
            fullText={t("repositories.page.subtitle", { path: repository.path, branch: repository.baseBranch, updated })}
          />}>
        {lanes && <RepositoryActionsMenu group={lanes} />}
      </PageHeader>
      {tab === "lanes" && <RadarView key="lanes" repositoryId={repository.id} section="lanes" />}
      {tab === "tasks" && <Tasks repositoryId={repository.id} />}
      {tab === "overlap" && <RadarView key="overlap" repositoryId={repository.id} section="overlap" overlapPage={overlapPage} />}
      {tab === "usage" && <RepositoryUsageTab repositoryId={repository.id} />}
      {tab === "settings" && <RepositorySettingsTab repository={repository} />}
    </TabbedPage>
  );
}
