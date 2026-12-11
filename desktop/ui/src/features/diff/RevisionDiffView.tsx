import { useEffect, useMemo, useState } from "react";
import { ApiError } from "../../api/apiError";
import type { ChangedFile, DiffFileContent, LaneHistory, RevisionKind } from "../../api/types/radar";
import { EmptyState } from "../../components/EmptyState";
import { LoadingOverlay } from "../../components/LoadingOverlay";
import { Topbar } from "@/components/shell/Topbar";
import { relativeTime } from "../../lib/format";
import { navigate } from "../../router/useRoute";
import { useStore } from "../../state/createStore";
import { radarStore, requireClient } from "../../state/stores";
import { DiffEditorPane } from "./DiffEditorPane";
import { DiffFileList } from "./DiffFileList";
import { cacheLaneFile, getCachedLaneFile, revisionFileKey } from "./laneFileCache";
import { Button } from "@/components/ui/button";
import { Eyebrow } from "../../components/Eyebrow";
import { DiffLayout } from "./DiffLayout";

interface RevisionDiffViewProps {
  repositoryId: string;
  laneId: string;
  kind: RevisionKind;
  sha: string;
  path: string | null;
}

interface RevisionEntry {
  title: string;
  detail: string | null;
  files: ChangedFile[];
}

const noOverlaps = new Set<string>();

function findEntry(history: LaneHistory, kind: RevisionKind, sha: string): RevisionEntry | null {
  const toChanged = (files: LaneHistory["uncommitted"]): ChangedFile[] =>
    files.map((file) => ({ path: file.path, changeKind: file.changeKind, committed: kind === "commit", uncommitted: false }));
  if (kind === "commit") {
    const commit = history.commits.find((candidate) => candidate.sha === sha);
    return commit
      ? {
          title: `Commit ${sha.slice(0, 7)} · ${commit.subject}`,
          detail: `${commit.author} · ${relativeTime(commit.committedAt)}`,
          files: toChanged(commit.files)
        }
      : null;
  }

  const stash = history.stashes.find((candidate) => candidate.sha === sha);
  return stash
    ? { title: `Stash · ${stash.message}`, detail: `stashed ${relativeTime(stash.createdAt)}`, files: toChanged(stash.files) }
    : null;
}

export function RevisionDiffView({ repositoryId, laneId, kind, sha, path }: RevisionDiffViewProps) {
  const [loaded, setLoaded] = useState<{ key: string; history: LaneHistory } | null>(null);
  const [loadedFile, setLoadedFile] = useState<{ key: string; file: DiffFileContent } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const historyKey = `${repositoryId}/${laneId}`;
  const history = loaded?.key === historyKey ? loaded.history : null;
  const lane = useStore(radarStore)[repositoryId]?.lanes.find((candidate) => candidate.id === laneId);
  const laneName = lane?.name ?? laneId;
  const entry = useMemo(() => (history ? findEntry(history, kind, sha) : null), [history, kind, sha]);
  const files = useMemo<ChangedFile[]>(
    () => entry?.files ?? (path ? [{ path, changeKind: "Modified", committed: kind === "commit", uncommitted: false }] : []),
    [entry, path, kind]
  );
  const selected = path ?? files[0]?.path ?? null;
  const fileKey = selected ? revisionFileKey(repositoryId, kind, sha, selected) : null;
  const file = fileKey && loadedFile?.key === fileKey ? loadedFile.file : null;
  const fallbackTitle = kind === "commit" ? `Commit ${sha.slice(0, 7)}` : "Stash";

  useEffect(() => {
    let current = true;
    setError(null);
    requireClient()
      .getLaneHistory(repositoryId, laneId)
      .then((next) => current && setLoaded({ key: `${repositoryId}/${laneId}`, history: next }))
      .catch(
        (reason: unknown) =>
          current && setError(reason instanceof ApiError ? reason.message : "The lane history could not be loaded.")
      );
    return () => {
      current = false;
    };
  }, [repositoryId, laneId]);

  useEffect(() => {
    let current = true;
    if (!selected || !fileKey) {
      return;
    }

    const cached = getCachedLaneFile(fileKey);
    if (cached) {
      setLoadedFile({ key: fileKey, file: cached });
      return;
    }

    requireClient()
      .getLaneRevisionFile(repositoryId, laneId, kind, sha, selected)
      .then((next) => {
        cacheLaneFile(fileKey, next);
        if (current) {
          setLoadedFile({ key: fileKey, file: next });
        }
      })
      .catch(
        (reason: unknown) =>
          current && setError(reason instanceof ApiError ? reason.message : "The file could not be loaded.")
      );
    return () => {
      current = false;
    };
  }, [repositoryId, laneId, kind, sha, selected, fileKey]);

  const missing = history !== null && entry === null && files.length === 0;

  return (
    <section className="flex h-full min-w-0 flex-col">
      <Topbar
        title={entry?.title ?? fallbackTitle}
        subtitle={entry?.detail ? `${laneName} · ${entry.detail}` : laneName}
      >
        <Button variant="ghost" onClick={() => navigate({ name: "lane", view: "diff", repositoryId, laneId, path: null })}>
          Whole lane
        </Button>
        <Button onClick={() => navigate({ name: "repositories", repositoryId })}>Back to repository</Button>
      </Topbar>
      {error ? (
        <EmptyState title="The diff isn't available" body={error} />
      ) : !history ? (
        <div className="relative flex-1">
          <LoadingOverlay label={`Loading ${kind === "commit" ? "the commit" : "the stash"}…`} />
        </div>
      ) : missing ? (
        <EmptyState
          title={kind === "commit" ? "This commit isn't in the lane anymore" : "This stash is gone"}
          body={
            kind === "commit"
              ? "It may have been rebased or the branch was reset."
              : "It may have been applied or dropped."
          }
        />
      ) : (
        <DiffLayout
          sidebar={
            <>
              <Eyebrow className="mb-2">Changed files</Eyebrow>
              <DiffFileList
                files={files}
                selected={selected}
                overlapping={noOverlaps}
                onSelect={(next) => navigate({ name: "revision", repositoryId, laneId, kind, sha, path: next })}
              />
            </>
          }
        >
          <div className="min-h-0 flex-1">
            <DiffEditorPane file={file} selected={selected} />
          </div>
        </DiffLayout>
      )}
    </section>
  );
}
