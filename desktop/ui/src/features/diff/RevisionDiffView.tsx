import { useEffect, useMemo, useState } from "react";
import { FileDiff } from "lucide-react";
import { ApiError } from "../../api/apiError";
import type { ChangedFile, DiffFileContent, LaneHistory, RevisionKind } from "../../api/types/radar";
import { EmptyState } from "../../components/EmptyState";
import { Hint } from "../../components/Hint";
import { LoadingOverlay } from "../../components/LoadingOverlay";
import { formatProblem, t } from "@/i18n";
import { relativeTime } from "../../lib/format";
import { navigate } from "../../router/useRoute";
import { requireClient } from "../../state/stores";
import { DiffEditorPane } from "./DiffEditorPane";
import { preloadDiffEditors } from "./diffEditors";
import { DiffFileList } from "./DiffFileList";
import { cacheLaneFile, getCachedLaneFile, revisionFileKey } from "./laneFileCache";
import { Button } from "@/components/ui/button";
import { Eyebrow } from "../../components/Eyebrow";
import { DiffLayout } from "./DiffLayout";
import { ExpandDiffButton } from "./ExpandDiffButton";
import { ExpandedDiff } from "./ExpandedDiff";
import type { OverlappingFiles } from "../../domain/radar/overlappingFiles";
import { useExpandedDiff } from "./useExpandedDiff";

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

const noOverlaps: OverlappingFiles = new Map();

function findEntry(history: LaneHistory, kind: RevisionKind, sha: string): RevisionEntry | null {
  const toChanged = (files: LaneHistory["uncommitted"]): ChangedFile[] =>
    files.map((file) => ({ path: file.path, changeKind: file.changeKind, committed: kind === "commit", uncommitted: false }));
  if (kind === "commit") {
    const commit = history.commits.find((candidate) => candidate.sha === sha);
    return commit
      ? {
          title: t("diff.revision.commitTitle", { sha: sha.slice(0, 7), subject: commit.subject }),
          detail: t("diff.revision.detail", { author: commit.author, age: relativeTime(commit.committedAt) }),
          files: toChanged(commit.files)
        }
      : null;
  }

  const stash = history.stashes.find((candidate) => candidate.sha === sha);
  return stash
    ? {
        title: t("diff.revision.stashTitle", { message: stash.message }),
        detail: t("diff.revision.stashed", { age: relativeTime(stash.createdAt) }),
        files: toChanged(stash.files)
      }
    : null;
}

export function RevisionDiffView({ repositoryId, laneId, kind, sha, path }: RevisionDiffViewProps) {
  const [loaded, setLoaded] = useState<{ key: string; history: LaneHistory } | null>(null);
  const [loadedFile, setLoadedFile] = useState<{ key: string; file: DiffFileContent } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const historyKey = `${repositoryId}/${laneId}`;
  const history = loaded?.key === historyKey ? loaded.history : null;
  const entry = useMemo(() => (history ? findEntry(history, kind, sha) : null), [history, kind, sha]);
  const files = useMemo<ChangedFile[]>(
    () => entry?.files ?? (path ? [{ path, changeKind: "Modified", committed: kind === "commit", uncommitted: false }] : []),
    [entry, path, kind]
  );
  const selected = path ?? files[0]?.path ?? null;
  const fileKey = selected ? revisionFileKey(repositoryId, kind, sha, selected) : null;
  const file = fileKey && loadedFile?.key === fileKey ? loadedFile.file : null;
  const fallbackTitle = kind === "commit" ? t("diff.revision.commit", { sha: sha.slice(0, 7) }) : t("diff.revision.stash");

  useEffect(preloadDiffEditors, []);

  useEffect(() => {
    let current = true;
    setError(null);
    requireClient()
      .getLaneHistory(repositoryId, laneId)
      .then((next) => current && setLoaded({ key: `${repositoryId}/${laneId}`, history: next }))
      .catch(
        (reason: unknown) =>
          current && setError(reason instanceof ApiError ? formatProblem(reason) : t("diff.historyLoadFailed"))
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
          current && setError(reason instanceof ApiError ? formatProblem(reason) : t("diff.fileLoadFailed"))
      );
    return () => {
      current = false;
    };
  }, [repositoryId, laneId, kind, sha, selected, fileKey]);

  const missing = history !== null && entry === null && files.length === 0;
  const expandable = history !== null && !missing && !error && files.length > 0;
  const expanded = useExpandedDiff(expandable);
  const revisionLabel = kind === "commit" ? sha.slice(0, 7) : t("diff.revision.stash");
  const selectFile = (next: string) => navigate({ name: "revision", repositoryId, laneId, kind, sha, path: next });

  return (
    <section className="flex h-full min-w-0 flex-col">
      <div className="flex min-h-9 flex-none items-center gap-2 border-b border-divider px-6 py-1.5 text-xs max-[720px]:px-3.5">
        <span className="min-w-0 truncate font-medium" title={entry?.title ?? fallbackTitle}>
          {entry?.title ?? fallbackTitle}
        </span>
        {entry?.detail && <span className="min-w-0 flex-1 truncate text-muted-foreground" title={entry.detail}>{entry.detail}</span>}
        {expandable && <ExpandDiffButton className="ml-auto" onClick={() => expanded.setOpen(true)} />}
        <Hint label={t("diff.wholeLane")} side="bottom">
          <Button
            size="icon-xs"
            variant="ghost"
            className={expandable ? undefined : "ml-auto"}
            aria-label={t("diff.wholeLane")}
            onClick={() => navigate({ name: "lane", view: "diff", repositoryId, laneId, path: null })}
          >
            <FileDiff aria-hidden="true" />
          </Button>
        </Hint>
      </div>
      {error ? (
        <EmptyState title={t("diff.unavailable")} body={error} />
      ) : !history ? (
        <div className="relative flex-1">
          <LoadingOverlay label={kind === "commit" ? t("diff.revision.loadingCommit") : t("diff.revision.loadingStash")} />
        </div>
      ) : missing ? (
        <EmptyState
          title={kind === "commit" ? t("diff.revision.commitGone.title") : t("diff.revision.stashGone.title")}
          body={kind === "commit" ? t("diff.revision.commitGone.body") : t("diff.revision.stashGone.body")}
          action={
            <Button size="sm" variant="outline" onClick={() => navigate({ name: "lane", view: "diff", repositoryId, laneId, path: null })}>
              {t("diff.wholeLane")}
            </Button>
          }
        />
      ) : (
        <DiffLayout
          sidebar={
            <>
              <Eyebrow className="mb-2">{t("diff.changedFiles")}</Eyebrow>
              <DiffFileList
                files={files}
                selected={selected}
                overlapping={noOverlaps}
                onSelect={selectFile}
              />
            </>
          }
        >
          <div className="min-h-0 flex-1">
            <DiffEditorPane file={file} selected={selected} />
          </div>
          <ExpandedDiff
            open={expanded.open}
            onOpenChange={expanded.setOpen}
            title={entry?.title ?? fallbackTitle}
            subtitle={entry?.detail ?? null}
            before={t("diff.expanded.parent")}
            after={revisionLabel}
            files={files}
            selected={selected}
            overlapping={noOverlaps}
            onSelect={selectFile}
            file={file}
          />
        </DiffLayout>
      )}
    </section>
  );
}
