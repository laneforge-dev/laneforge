import { useMemo } from "react";
import { CircleDashed, FileText, LayoutGrid, RefreshCw } from "lucide-react";
import { t } from "@/i18n";
import { StatusIcon } from "@/components/StatusIcon";
import { HeaderAction } from "@/components/HeaderAction";
import { SubPageLayout, type SubPageNavGroup } from "@/components/shell/SubPageLayout";
import type { RadarRepoModel } from "../../../domain/radar/workspaceRadar";
import { relativeTime } from "../../../lib/format";
import { useNow } from "../../../lib/useNow";
import { usePageShortcut } from "../../../lib/usePageShortcut";
import { useStore } from "../../../state/createStore";
import { overlapNavHiddenStore, setOverlapNavHidden } from "../../../state/sidebar";
import type { OverlapPage } from "../../../router/route";
import { openOverlapPage } from "./overlapNavigation";
import { RadarLoading, SnapshotError, useRecheck } from "../lanes/RadarStatus";
import { buildOverlapReport, comparedLaneCount } from "../../../domain/radar/overlapReport";
import { FilesPage, OverviewPage, PairsPage, UncheckedPage } from "./OverlapPages";

interface OverlapTabProps {
  repo: RadarRepoModel;
  page: OverlapPage;
}

const checkAgainKey = "r";

export function OverlapTab({ repo, page }: OverlapTabProps) {
  const report = useMemo(() => buildOverlapReport(repo), [repo]);
  const recheck = useRecheck(repo.repository.id);
  const now = useNow(30_000);
  const snapshot = repo.snapshot;
  const repositoryId = repo.repository.id;
  const select = (next: OverlapPage) => openOverlapPage(repositoryId, next);
  const navHidden = useStore(overlapNavHiddenStore);

  usePageShortcut({ key: checkAgainKey }, () => void recheck.run(), page === "overview" && snapshot !== null && !recheck.busy);

  const groups: SubPageNavGroup<OverlapPage>[] = [
    {
      id: "radar",
      label: t("overlap.nav.radar"),
      items: [{ id: "overview", label: t("overlap.overview.title"), icon: <LayoutGrid /> }]
    },
    {
      id: "overlaps",
      label: t("overlap.nav.overlaps"),
      items: [
        {
          id: "conflicts",
          label: t("overlap.conflicts.title"),
          icon: <StatusIcon tone="error" />,
          count: report.conflicts.length,
          description: t("overlap.nav.pairs", { count: report.conflicts.length })
        },
        {
          id: "shared",
          label: t("overlap.shared.title"),
          icon: <StatusIcon tone="warning" />,
          count: report.shared.length,
          description: t("overlap.nav.pairs", { count: report.shared.length })
        },
        {
          id: "files",
          label: t("overlap.files.title"),
          icon: <FileText className="text-muted-foreground" />,
          count: report.files.length,
          description: t("overlap.nav.files", { count: report.files.length })
        }
      ]
    },
    {
      id: "lanes",
      label: t("overlap.nav.lanes"),
      items: [
        {
          id: "unchecked",
          label: t("overlap.unchecked.title"),
          icon: <CircleDashed className="text-muted-foreground" />,
          count: report.unchecked.length,
          description: t("overlap.nav.uncheckedCount", { count: report.unchecked.length })
        }
      ]
    }
  ];

  const body = () => {
    if (!snapshot) {
      return <RadarLoading />;
    }
    switch (page) {
      case "overview":
        return (
          <OverviewPage
            repositoryId={repositoryId}
            report={report}
            subtitle={t("overlap.overview.subtitle", { count: comparedLaneCount(report), branch: snapshot.baseBranch, time: relativeTime(snapshot.analyzedAt, now) })}
            onSelect={select}
            checkAgain={
              <HeaderAction
                label={t("overlap.overview.checkAgain")}
                icon={<RefreshCw aria-hidden="true" />}
                keys={[checkAgainKey.toUpperCase()]}
                loading={recheck.busy}
                onClick={() => void recheck.run()}
              />
            }
          />
        );
      case "conflicts":
        return <PairsPage kind="conflict" repositoryId={repositoryId} pairs={report.conflicts} />;
      case "shared":
        return <PairsPage kind="shared" repositoryId={repositoryId} pairs={report.shared} />;
      case "files":
        return <FilesPage repositoryId={repositoryId} files={report.files} />;
      case "unchecked":
        return <UncheckedPage repositoryId={repositoryId} unchecked={report.unchecked} baseBranch={snapshot.baseBranch} />;
    }
  };

  return (
    <SubPageLayout
      id={`overlap-${repositoryId}`}
      label={t("overlap.nav.label")}
      stripLabel={t("overlap.nav.strip")}
      pane={{
        hidden: navHidden,
        onHiddenChange: setOverlapNavHidden,
        expandLabel: t("overlap.nav.expand"),
        collapseLabel: t("overlap.nav.collapse"),
        toggleCommand: "toggle-overlap-nav"
      }}
      groups={groups}
      value={page}
      onChange={select}
    >
      {snapshot?.error && <SnapshotError repositoryId={repositoryId} error={snapshot.error} analyzedAt={snapshot.analyzedAt} />}
      {body()}
    </SubPageLayout>
  );
}
