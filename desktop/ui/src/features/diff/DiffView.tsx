import { useEffect, useMemo, useState } from "react";
import { ApiError } from "../../api/apiError";
import type { DiffFileContent, LaneDiff, LaneHistory } from "../../api/types/radar";
import { EmptyState } from "../../components/EmptyState";
import { Button } from "@/components/ui/button";
import { Topbar } from "@/components/shell/Topbar";
import { Eyebrow } from "../../components/Eyebrow";
import { RiskTag } from "../../components/RiskTag";
import { navigate } from "../../router/useRoute";
import { useStore } from "../../state/createStore";
import { radarStore, requireClient } from "../../state/stores";
import { LoadingOverlay } from "../../components/LoadingOverlay";
import { cacheLaneFile, getCachedLaneFile, laneFileKey, laneRevision } from "./laneFileCache";
import { DiffEditorPane } from "./DiffEditorPane";
import { DiffFileList } from "./DiffFileList";
import { DiffLayout } from "./DiffLayout";
import { fileName } from "./fileTree";
import { LaneCommitList } from "./LaneCommitList";
import { OverlapCallout } from "./OverlapCallout";

interface DiffViewProps {
  repositoryId: string;
  laneId: string;
  path: string | null;
  onDiscard?: (path: string) => void;
}

export function DiffView({ repositoryId, laneId, path, onDiscard }: DiffViewProps) {
  const [loaded, setLoaded] = useState<{ key: string; diff: LaneDiff } | null>(null);
  const [loadedFile, setLoadedFile] = useState<{ identity: string; file: DiffFileContent } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [history, setHistory] = useState<{ key: string; history: LaneHistory } | null>(null);
  const key = `${repositoryId}/${laneId}`;
  const diff = loaded?.key === key ? loaded.diff : null;
  const snapshot = useStore(radarStore)[repositoryId];
  const lane = snapshot?.lanes.find((candidate) => candidate.id === laneId);
  const selected = path ?? diff?.changedFiles[0]?.path ?? null;
  const revision = laneRevision(lane);
  const file = selected && loadedFile?.identity === `${key}/${selected}` ? loadedFile.file : null;
  const overlapping = useMemo(
    () =>
      new Set(
        (snapshot?.overlaps ?? [])
          .filter((overlap) => overlap.lanes.some((entry) => entry.laneId === laneId))
          .map((overlap) => overlap.path)
      ),
    [snapshot, laneId]
  );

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
      .catch(
        (reason: unknown) =>
          current && setError(reason instanceof ApiError ? reason.message : "The diff could not be loaded.")
      );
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
      .catch(
        (reason: unknown) =>
          current && setError(reason instanceof ApiError ? reason.message : "The file could not be loaded.")
      );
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

  return (
    <section className="flex h-full min-w-0 flex-col">
      <Topbar
        title={lane?.name ?? laneId}
        subtitle={
          diff ? (
            <>
              {`against ${diff.baseBranch} at ${diff.mergeBaseCommit.slice(0, 8)} · ${diff.changedFiles.length} changed ${diff.changedFiles.length === 1 ? "file" : "files"}`}
              {(additions > 0 || deletions > 0) && (
                <>
                  {" · "}
                  <span className="text-good">+{additions}</span> <span className="text-warn">−{deletions}</span>
                </>
              )}
            </>
          ) : undefined
        }
      >
        {overlapping.size > 0 && (
          <RiskTag level="high">
            {overlapping.size} shared {overlapping.size === 1 ? "file" : "files"}
          </RiskTag>
        )}
        <Button onClick={() => navigate({ name: "repositories", repositoryId })}>Back to repository</Button>
      </Topbar>
      {error ? (
        <EmptyState title="The diff isn't available" body={error} />
      ) : !diff ? (
        <div className="relative flex-1">
          <LoadingOverlay label={`Loading the diff for ${lane?.name ?? laneId}…`} />
        </div>
      ) : diff.changedFiles.length === 0 ? (
        <EmptyState title="No changes in this lane" body={`This lane matches ${diff.baseBranch}.`} />
      ) : (
        <DiffLayout
          sidebar={
            <>
              <Eyebrow className="mb-2">Changed files</Eyebrow>
              <DiffFileList
                files={diff.changedFiles}
                selected={selected}
                overlapping={overlapping}
                onSelect={(next) => navigate({ name: "lane", view: "diff", repositoryId, laneId, path: next })}
                onDiscard={onDiscard}
              />
              <LaneCommitList repositoryId={repositoryId} laneId={laneId} history={laneHistory} />
            </>
          }
        >
          {selected && otherLanes.length > 0 && <OverlapCallout repositoryId={repositoryId} path={selected} lanes={otherLanes} />}
          {selected && (
            <h3>
              <code title={selected}>{fileName(selected)}</code>
              {selectedFile?.additions !== undefined && (
                <small className="ml-2 font-mono">
                  <span className="text-good">+{selectedFile.additions}</span> <span className="text-warn">−{selectedFile.deletions ?? 0}</span>
                </small>
              )}
              <small className="ml-2 font-normal text-muted-foreground">{selected}</small>
            </h3>
          )}
          <div className="min-h-0 flex-1">
            <DiffEditorPane file={file} selected={selected} />
          </div>
        </DiffLayout>
      )}
    </section>
  );
}
