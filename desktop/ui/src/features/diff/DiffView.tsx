import { useEffect, useMemo, useState } from "react";
import { InlineCode } from "@/components/Code";
import { ApiError } from "../../api/apiError";
import type { DiffFileContent, LaneDiff, LaneHistory } from "../../api/types/radar";
import { EmptyState } from "../../components/EmptyState";
import { Button } from "@/components/ui/button";
import { Eyebrow } from "../../components/Eyebrow";
import { Badge } from "@/components/ui/badge";
import { formatProblem, t } from "@/i18n";
import { navigate } from "../../router/useRoute";
import { useStore } from "../../state/createStore";
import { radarStore, requireClient } from "../../state/stores";
import { LoadingOverlay } from "../../components/LoadingOverlay";
import { cacheLaneFile, getCachedLaneFile, laneFileKey, laneRevision } from "./laneFileCache";
import { ChangeCount } from "./ChangeCount";
import { DiffEditorPane } from "./DiffEditorPane";
import { preloadDiffEditors } from "./diffEditors";
import { DiffFileList } from "./DiffFileList";
import { DiffLayout } from "./DiffLayout";
import { fileName, folderPath } from "./fileTree";
import { LaneCommitList } from "./LaneCommitList";
import { OverlapCallout } from "./OverlapCallout";
import { StatusIcon } from "@/components/StatusIcon";
import { ExpandDiffButton } from "./ExpandDiffButton";
import { ExpandedDiff } from "./ExpandedDiff";
import { useExpandedDiff } from "./useExpandedDiff";

interface DiffViewProps {
  repositoryId: string;
  laneId: string;
  path: string | null;
  onDiscard?: (path: string) => void;
}

function problemText(reason: unknown, fallback: string): string {
  return reason instanceof ApiError ? formatProblem(reason) : fallback;
}

export function DiffView({ repositoryId, laneId, path, onDiscard }: DiffViewProps) {
  const [loaded, setLoaded] = useState<{ key: string; diff: LaneDiff } | null>(null);
  const [loadedFile, setLoadedFile] = useState<{ identity: string; file: DiffFileContent } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [fileError, setFileError] = useState<{ identity: string; message: string } | null>(null);
  const [shown, setShown] = useState<{ key: string; path: string } | null>(null);
  const [history, setHistory] = useState<{ key: string; history: LaneHistory } | null>(null);
  const key = `${repositoryId}/${laneId}`;
  const diff = loaded?.key === key ? loaded.diff : null;
  const snapshot = useStore(radarStore)[repositoryId];
  const lane = snapshot?.lanes.find((candidate) => candidate.id === laneId);
  const laneName = lane?.name ?? laneId;
  const preferred = path ?? (shown?.key === key ? shown.path : null) ?? lane?.changedFiles[0]?.path ?? null;
  const selected = diff && !diff.changedFiles.some((changed) => changed.path === preferred) ? (diff.changedFiles[0]?.path ?? null) : preferred;
  const revision = laneRevision(lane);
  const file = selected && loadedFile?.identity === `${key}/${selected}` ? loadedFile.file : null;
  const overlapping = useMemo(
    () =>
      new Map(
        (snapshot?.overlaps ?? [])
          .filter((overlap) => overlap.lanes.some((entry) => entry.laneId === laneId))
          .map((overlap) => [overlap.path, overlap.lanes.filter((entry) => entry.laneId !== laneId).map((entry) => entry.laneName)] as const)
      ),
    [snapshot, laneId]
  );

  useEffect(preloadDiffEditors, []);

  useEffect(() => {
    if (selected) {
      setShown({ key, path: selected });
    }
  }, [key, selected]);

  useEffect(() => {
    let current = true;
    requireClient()
      .getLaneHistory(repositoryId, laneId)
      .then((next) => current && setHistory({ key: `${repositoryId}/${laneId}`, history: next }))
      .catch(() => undefined);
    return () => {
      current = false;
    };
  }, [repositoryId, laneId, revision]);

  useEffect(() => {
    let current = true;
    setError(null);
    requireClient()
      .getLaneDiff(repositoryId, laneId)
      .then((next) => current && setLoaded({ key: `${repositoryId}/${laneId}`, diff: next }))
      .catch((reason: unknown) => current && setError(problemText(reason, t("diff.loadFailed"))));
    return () => {
      current = false;
    };
  }, [repositoryId, laneId, revision]);

  useEffect(() => {
    let current = true;
    if (!selected) {
      return;
    }

    const identity = `${repositoryId}/${laneId}/${selected}`;
    const cacheKey = laneFileKey(repositoryId, laneId, revision, selected);
    const cached = getCachedLaneFile(cacheKey);
    if (cached) {
      setLoadedFile({ identity, file: cached });
    }

    requireClient()
      .getLaneFile(repositoryId, laneId, selected)
      .then((next) => {
        cacheLaneFile(cacheKey, next);
        if (current) {
          setLoadedFile({ identity, file: next });
        }
      })
      .catch((reason: unknown) => current && setFileError({ identity, message: problemText(reason, t("diff.fileLoadFailed")) }));
    return () => {
      current = false;
    };
  }, [repositoryId, laneId, selected, revision]);

  const otherLanes = selected
    ? (snapshot?.overlaps.find((overlap) => overlap.path === selected)?.lanes ?? []).filter((entry) => entry.laneId !== laneId)
    : [];
  const laneHistory = history?.key === key ? history.history : null;
  const additions = diff?.changedFiles.reduce((sum, changed) => sum + (changed.additions ?? 0), 0) ?? 0;
  const deletions = diff?.changedFiles.reduce((sum, changed) => sum + (changed.deletions ?? 0), 0) ?? 0;
  const selectedFile = diff?.changedFiles.find((changed) => changed.path === selected);
  const fileErrorText = fileError && fileError.identity === `${key}/${selected}` ? fileError.message : null;
  const expanded = useExpandedDiff(diff !== null && diff.changedFiles.length > 0);
  const branch = lane?.branch ?? laneName;
  const selectFile = (next: string) => navigate({ name: "lane", view: "diff", repositoryId, laneId, path: next });

  return (
    <section className="flex h-full min-w-0 flex-col">
      {error ? (
        <EmptyState title={t("diff.unavailable")} body={error} />
      ) : !diff ? (
        <div className="relative flex-1">
          <LoadingOverlay label={t("diff.loadingLane", { lane: laneName })} />
        </div>
      ) : diff.changedFiles.length === 0 ? (
        <EmptyState
          title={t("diff.empty.title")}
          body={t("diff.empty.body", { base: diff.baseBranch })}
          action={
            <Button size="sm" variant="outline" onClick={() => navigate({ name: "lane", view: "chat", repositoryId, laneId, path: null })}>
              {t("diff.backToChat")}
            </Button>
          }
        />
      ) : (
        <DiffLayout
          sidebar={
            <>
              <Eyebrow className="mb-1">{t("diff.changedFiles")}</Eyebrow>
              <p className="mb-3 flex flex-wrap items-center gap-x-1.5 gap-y-1 text-xs text-muted-foreground">
                <span>{t("diff.summary", { count: diff.changedFiles.length, base: diff.baseBranch, sha: diff.mergeBaseCommit.slice(0, 8) })}</span>
                {(additions > 0 || deletions > 0) && <ChangeCount additions={additions} deletions={deletions} className="text-xs" />}
                {overlapping.size > 0 && (
                  <Badge variant="secondary" className="gap-1">
                    <StatusIcon tone="warning" className="size-3" />
                    {t("diff.sharedFiles", { count: overlapping.size })}
                  </Badge>
                )}
              </p>
              <DiffFileList
                files={diff.changedFiles}
                selected={selected}
                overlapping={overlapping}
                onSelect={selectFile}
                onDiscard={onDiscard}
              />
              <LaneCommitList repositoryId={repositoryId} laneId={laneId} history={laneHistory} />
            </>
          }
        >
          {selected && otherLanes.length > 0 && <OverlapCallout repositoryId={repositoryId} path={selected} lanes={otherLanes} />}
          {selected && (
            <div className="flex min-w-0 items-center gap-2">
              <h3 className="flex min-w-0 items-baseline gap-2">
                <InlineCode title={selected} className="bg-transparent px-0 text-[13px]">{fileName(selected)}</InlineCode>
                {selectedFile?.additions !== undefined && <ChangeCount additions={selectedFile.additions} deletions={selectedFile.deletions ?? 0} />}
                {folderPath(selected) && <small className="min-w-0 truncate font-normal text-muted-foreground">{folderPath(selected)}</small>}
              </h3>
              <ExpandDiffButton className="ml-auto" onClick={() => expanded.setOpen(true)} />
            </div>
          )}
          <div className="min-h-0 flex-1">
            <DiffEditorPane
              file={file}
              selected={selected}
              error={fileErrorText}
            />
          </div>
          <ExpandedDiff
            open={expanded.open}
            onOpenChange={expanded.setOpen}
            title={laneName}
            subtitle={t("diff.expanded.against", { branch, base: diff.baseBranch })}
            before={diff.baseBranch}
            beforeLabel={t("diff.expanded.mergeBase", { base: diff.baseBranch })}
            beforeHint={(lane?.behindBy ?? 0) > 0 ? t("diff.expanded.mergeBaseMoved", { base: diff.baseBranch }) : null}
            after={branch}
            files={diff.changedFiles}
            selected={selected}
            overlapping={overlapping}
            onSelect={selectFile}
            file={file}
            error={fileErrorText}
          />
        </DiffLayout>
      )}
    </section>
  );
}
