import { useMemo } from "react";
import { t } from "@/i18n";
import { StatusIcon } from "@/components/StatusIcon";
import { ArrowUpRight } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Hint } from "../../../components/Hint";
import type { PendingInput } from "../../../api/types/pendingInputs";
import { buildOverlapReport } from "../../../domain/radar/overlapReport";
import { repoOverlapSummary } from "../../../domain/radar/laneRows";
import type { RadarRepoModel } from "../../../domain/radar/workspaceRadar";
import { RadarLoading, SnapshotError } from "./RadarStatus";
import { laneErrors } from "./radarDetails";
import { EmptyState } from "../../../components/EmptyState";
import { openOverlapPage } from "../overlap/overlapNavigation";
import { RadarLaneList } from "./RadarLaneList";

export type RadarSection = "lanes" | "overlap";

interface RadarRepositoryContentProps {
  repo: RadarRepoModel;
  pending: Map<string, PendingInput>;
  now: number;
  showHeader?: boolean;
  showName?: boolean;
  filtering?: boolean;
}

export function NoLanes({ baseBranch }: { baseBranch: string }) {
  return <EmptyState title={t("radar.lanes.emptyTitle")} body={t("radar.lanes.empty", { branch: baseBranch })} />;
}

export function hasVisibleLanes(repo: RadarRepoModel): boolean {
  return repo.lanes.some((lane) => !lane.isMain || lane.fileCount > 0);
}

export function RepoOverlapLine({ repo }: { repo: RadarRepoModel }) {
  const summary = useMemo(() => repoOverlapSummary(repo), [repo]);
  const page = useMemo(() => {
    const report = buildOverlapReport(repo);
    return report.conflicts.length > 0 ? "conflicts" : report.shared.length > 0 ? "shared" : "overview";
  }, [repo]);
  if (!summary) {
    return null;
  }

  return (
    <span data-overlap-line="" className="flex min-w-0">
      <Hint label={t("radar.lanes.overlapView")}>
        <Button variant="ghost" size="xs" className="max-w-full min-w-0 shrink gap-1.5 font-normal" onClick={() => openOverlapPage(repo.repository.id, page)}>
          <StatusIcon tone="warning" />
          <span className="min-w-0 truncate">{t("radar.lanes.overlapLine", { lanes: summary.lanes, files: summary.files })}</span>
          <span className="sr-only">{t("radar.lanes.overlapView")}</span>
          <ArrowUpRight aria-hidden="true" />
        </Button>
      </Hint>
    </span>
  );
}

export function repoLaneMeta(repo: RadarRepoModel): string {
  return t("radar.repo.meta", {
    lanes: repo.lanes.filter((lane) => !lane.isMain).length,
    base: repo.snapshot?.baseBranch ?? repo.repository.baseBranch
  });
}

export function RadarRepositoryContent({ repo, pending, now, showHeader = true, showName = true, filtering = false }: RadarRepositoryContentProps) {
  const { repository, snapshot } = repo;
  const id = repository.id;
  const errors = useMemo(() => laneErrors(snapshot), [snapshot]);

  if (!snapshot) {
    return <RadarLoading />;
  }

  const lanes = repo.lanes.filter((lane) => !lane.isMain || lane.fileCount > 0);

  return (
    <>
      {snapshot.error && <SnapshotError repositoryId={id} error={snapshot.error} analyzedAt={snapshot.analyzedAt} />}
      {lanes.length === 0 && !filtering && <NoLanes baseBranch={repository.baseBranch} />}
      {(lanes.length > 0 || filtering) && (
        <section aria-labelledby={`radar-lanes-${id}`} className="grid gap-2">
          <div className={showHeader ? "flex min-w-0 flex-wrap items-baseline gap-x-3 gap-y-1" : "sr-only"}>
            <h3 id={`radar-lanes-${id}`} className="flex min-w-0 items-baseline gap-2 text-[13px] font-semibold">
              {showName && <span className="truncate">{repository.name}</span>}
              <span className={showName ? "flex-none text-xs font-normal text-muted-foreground" : "text-xs font-normal text-muted-foreground"}>{repoLaneMeta(repo)}</span>
            </h3>
            {showHeader && lanes.length > 0 && (
              <span className="ml-auto min-w-0">
                <RepoOverlapLine repo={repo} />
              </span>
            )}
          </div>
          {lanes.length === 0 ? (
            <EmptyState size="sm" title={t("radar.filter.noMatch")} />
          ) : (
            <RadarLaneList repo={repo} errors={errors} pending={pending} now={now} />
          )}
        </section>
      )}
    </>
  );
}
