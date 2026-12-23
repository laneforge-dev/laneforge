import { useEffect, useRef } from "react";
import type { LaneGitStatus, LanePullRequestStatus } from "../../api/types/laneGit";
import { formatProblem, t } from "@/i18n";
import { ApiError } from "../../api/apiError";
import { createStore, useStore } from "../../state/createStore";
import { requireClient } from "../../state/stores";

const pullRequestRefreshMs = 60_000;
const revisionSettleMs = 300;

interface LaneGitEntry {
  status: LaneGitStatus | null;
  pullRequest: LanePullRequestStatus | null;
  error: string | null;
}

const emptyEntry: LaneGitEntry = { status: null, pullRequest: null, error: null };

export const laneGitStore = createStore<Record<string, LaneGitEntry>>({});

const statusRequestCounts = new Map<string, number>();

function statusRequestCount(key: string): number {
  return statusRequestCounts.get(key) ?? 0;
}

function laneGitKey(repositoryId: string, laneId: string): string {
  return `${repositoryId}|${laneId}`;
}

function update(key: string, change: Partial<LaneGitEntry>): void {
  laneGitStore.set((current) => ({ ...current, [key]: { ...(current[key] ?? emptyEntry), ...change } }));
}

export async function refreshLaneGitStatus(repositoryId: string, laneId: string): Promise<void> {
  const key = laneGitKey(repositoryId, laneId);
  statusRequestCounts.set(key, statusRequestCount(key) + 1);
  try {
    update(key, { status: await requireClient().getLaneGitStatus(repositoryId, laneId), error: null });
  } catch (error) {
    update(key, { error: error instanceof ApiError ? formatProblem(error) : t("repositories.lane.git.statusUnavailable") });
  }
}

async function refreshLanePullRequest(repositoryId: string, laneId: string): Promise<void> {
  const key = laneGitKey(repositoryId, laneId);
  try {
    update(key, { pullRequest: await requireClient().getLanePullRequest(repositoryId, laneId) });
  } catch {
    update(key, { pullRequest: null });
  }
}

export async function refreshLaneGit(repositoryId: string, laneId: string): Promise<void> {
  await Promise.all([refreshLaneGitStatus(repositoryId, laneId), refreshLanePullRequest(repositoryId, laneId)]);
}

export function useLaneGit(repositoryId: string, laneId: string | null, revision: string): LaneGitEntry {
  const entries = useStore(laneGitStore);
  const key = laneId ? laneGitKey(repositoryId, laneId) : null;

  const loaded = useRef<{ key: string; revision: string } | null>(null);

  useEffect(() => {
    if (!laneId) {
      return;
    }

    const laneKey = laneGitKey(repositoryId, laneId);
    if (loaded.current?.key !== laneKey) {
      loaded.current = { key: laneKey, revision };
      void refreshLaneGitStatus(repositoryId, laneId);
      return;
    }

    if (loaded.current.revision === revision) {
      return;
    }

    const requestsBeforeRevision = statusRequestCount(laneKey);
    const timer = window.setTimeout(() => {
      loaded.current = { key: laneKey, revision };
      const requestedSinceRevision = statusRequestCount(laneKey) > requestsBeforeRevision;
      if (!requestedSinceRevision || laneGitStore.get()[laneKey]?.error) {
        void refreshLaneGitStatus(repositoryId, laneId);
      }
    }, revisionSettleMs);
    return () => window.clearTimeout(timer);
  }, [repositoryId, laneId, revision]);

  useEffect(() => {
    if (!laneId) {
      return;
    }

    void refreshLanePullRequest(repositoryId, laneId);
    const timer = window.setInterval(() => {
      if (document.visibilityState === "visible") {
        void refreshLanePullRequest(repositoryId, laneId);
      }
    }, pullRequestRefreshMs);
    const onVisible = () => {
      if (document.visibilityState === "visible") {
        void refreshLanePullRequest(repositoryId, laneId);
      }
    };
    document.addEventListener("visibilitychange", onVisible);
    return () => {
      window.clearInterval(timer);
      document.removeEventListener("visibilitychange", onVisible);
    };
  }, [repositoryId, laneId]);

  return (key && entries[key]) || emptyEntry;
}
