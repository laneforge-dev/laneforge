import { useEffect } from "react";
import type { LaneGitStatus, LanePullRequestStatus } from "../../../api/types/laneGit";
import { createStore, useStore } from "../../../state/createStore";
import { requireClient } from "../../../state/stores";

export const pullRequestRefreshMs = 60_000;

export interface LaneGitEntry {
  status: LaneGitStatus | null;
  pullRequest: LanePullRequestStatus | null;
  error: string | null;
}

const emptyEntry: LaneGitEntry = { status: null, pullRequest: null, error: null };

export const laneGitStore = createStore<Record<string, LaneGitEntry>>({});

export function laneGitKey(repositoryId: string, laneId: string): string {
  return `${repositoryId}|${laneId}`;
}

function update(key: string, change: Partial<LaneGitEntry>): void {
  laneGitStore.set((current) => ({ ...current, [key]: { ...(current[key] ?? emptyEntry), ...change } }));
}

export async function refreshLaneGitStatus(repositoryId: string, laneId: string): Promise<void> {
  const key = laneGitKey(repositoryId, laneId);
  try {
    update(key, { status: await requireClient().getLaneGitStatus(repositoryId, laneId), error: null });
  } catch (error) {
    update(key, { error: error instanceof Error ? error.message : "Git status is unavailable." });
  }
}

export async function refreshLanePullRequest(repositoryId: string, laneId: string): Promise<void> {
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

  useEffect(() => {
    if (laneId) {
      void refreshLaneGitStatus(repositoryId, laneId);
    }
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
