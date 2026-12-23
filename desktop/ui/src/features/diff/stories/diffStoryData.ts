import { ApiError } from "../../../api/apiError";
import type { ApiClient } from "../../../api/apiClient";
import type { ChangedFile, LaneDiff, LaneFile, LaneHistory, LaneRevisionFile, RadarSnapshot } from "../../../api/types/radar";
import { radarStore, hostStore } from "../../../state/stores";
import { lane, snapshot } from "../../../test/fixtures";
import { clearLaneFileCache } from "../laneFileCache";

export const commitSha = "a41c9e2d7f03b1dc92e550aa1b2c3d4e5f607182";
export const stashSha = "5ab0e1c2d3f4a5b6c7d8e9f00112233445566778";

export const laneFiles: ChangedFile[] = [
  { path: "src/auth/tokenRefresh.ts", changeKind: "Modified", committed: true, uncommitted: false, additions: 11, deletions: 5 },
  { path: "src/auth/errors.ts", changeKind: "Modified", committed: true, uncommitted: true, additions: 5, deletions: 1 },
  { path: "src/http/retryPolicy.ts", changeKind: "Modified", committed: true, uncommitted: false, additions: 2, deletions: 2 },
  { path: "src/legacy/sessionClock.ts", changeKind: "Deleted", committed: true, uncommitted: false, additions: 0, deletions: 7 },
  { path: "test/auth/tokenRefresh.test.ts", changeKind: "Added", committed: false, uncommitted: true, additions: 18, deletions: 0 },
  { path: "assets/provider-logo.png", changeKind: "Modified", committed: true, uncommitted: false },
  { path: "pnpm-lock.yaml", changeKind: "Modified", committed: true, uncommitted: false, additions: 1284, deletions: 312 }
];

const original = `export async function refresh(session: Session) {
  const expiry = session.expiresAt;
  try {
    return await provider.refresh(session);
  } catch (error) {
    throw error;
  }
}
`;

const modified = `export async function refresh(session: Session) {
  const expiry = toUtc(session.expiresAt);
  const window = refreshWindow(expiry);
  try {
    return await withTimeoutRetry(() => provider.refresh(session), 1);
  } catch (error) {
    throw new RefreshFailedError(error, window);
  }
}
`;

export const history: LaneHistory = {
  repositoryId: "repo-1",
  laneId: "lane-1",
  hasMoreCommits: false,
  uncommitted: [{ path: "test/auth/tokenRefresh.test.ts", changeKind: "Added" }],
  commits: [
    {
      sha: commitSha,
      subject: "Retry once when the provider times out",
      author: "Codex",
      committedAt: new Date(Date.now() - 12 * 60_000).toISOString(),
      files: [
        { path: "src/http/retryPolicy.ts", changeKind: "Modified" },
        { path: "src/auth/tokenRefresh.ts", changeKind: "Modified" }
      ]
    },
    {
      sha: "7f03b1d0c92e550a41c9e2d7f03b1dc92e550aa1",
      subject: "Normalize the token expiry to UTC",
      author: "Codex",
      committedAt: new Date(Date.now() - 38 * 60_000).toISOString(),
      files: [{ path: "src/auth/tokenRefresh.ts", changeKind: "Modified" }]
    }
  ],
  stashes: [
    {
      reference: "stash@{0}",
      sha: stashSha,
      message: "WIP: provider fake with timeouts",
      createdAt: new Date(Date.now() - 2 * 3_600_000).toISOString(),
      files: [{ path: "test/auth/tokenRefresh.test.ts", changeKind: "Added" }]
    }
  ]
};

export interface DiffScenario {
  files?: ChangedFile[];
  history?: LaneHistory;
  pending?: boolean;
  failure?: boolean;
  overlapping?: boolean;
}

function diffOf(files: ChangedFile[]): LaneDiff {
  return { repositoryId: "repo-1", laneId: "lane-1", baseBranch: "main", mergeBaseCommit: "c3a9f0e1b2d4", headCommit: "a41c9e2d", changedFiles: files };
}

function fileOf(path: string): LaneFile {
  return {
    repositoryId: "repo-1",
    laneId: "lane-1",
    path,
    mergeBaseCommit: "c3a9f0e1b2d4",
    original: laneFiles.find((file) => file.path === path)?.changeKind === "Added" ? null : original,
    modified,
    isBinary: path.endsWith(".png"),
    isTooLarge: path === "pnpm-lock.yaml"
  };
}

function revisionFileOf(path: string): LaneRevisionFile {
  return { ...fileOf(path), commit: commitSha, parentCommit: null };
}

const never = () => new Promise<never>(() => undefined);
const failed = () => Promise.reject(new ApiError(404, "Lane not found", "Lane lf/oauth-refresh was not found.", null, {}));

function radar(overlapping: boolean): RadarSnapshot {
  return snapshot({
    lanes: [lane({ id: "lane-1", name: "OAuth refresh", branch: "lf/oauth-refresh" }), lane({ id: "lane-2", name: "Retry policy", branch: "lf/retry-policy" })],
    overlaps: overlapping
      ? [
          {
            path: "src/auth/tokenRefresh.ts",
            risk: "High",
            summary: { code: "Story.Overlap", text: "Same lines", values: {} },
            lanes: [
              { laneId: "lane-1", laneName: "OAuth refresh", laneBranch: "lf/oauth-refresh", changeKind: "Modified", committed: true, uncommitted: false },
              { laneId: "lane-2", laneName: "Retry policy", laneBranch: "lf/retry-policy", changeKind: "Modified", committed: true, uncommitted: false }
            ]
          }
        ]
      : []
  });
}

export function seedDiff(scenario: DiffScenario) {
  clearLaneFileCache();
  radarStore.set({ "repo-1": radar(scenario.overlapping ?? false) });
  const client = {
    getLaneDiff: () => (scenario.failure ? failed() : scenario.pending ? never() : Promise.resolve(diffOf(scenario.files ?? laneFiles))),
    getLaneFile: (_repositoryId: string, _laneId: string, path: string) => Promise.resolve(fileOf(path)),
    getLaneHistory: () => (scenario.failure ? failed() : scenario.pending ? never() : Promise.resolve(scenario.history ?? history)),
    getLaneRevisionFile: (_repositoryId: string, _laneId: string, _kind: string, _sha: string, path: string) => Promise.resolve(revisionFileOf(path))
  } as unknown as ApiClient;
  hostStore.set({ kind: "connected", client, streamConnected: true });
}

export function resetDiff() {
  radarStore.set({});
  hostStore.set({ kind: "starting" });
  clearLaneFileCache();
}
