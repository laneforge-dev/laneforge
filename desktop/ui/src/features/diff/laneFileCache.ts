import type { DiffFileContent, Lane, RevisionKind } from "../../api/types/radar";

const MAX_FILES = 20;

const files = new Map<string, DiffFileContent>();

export function laneRevision(lane: Lane | undefined): string {
  if (!lane) {
    return "";
  }

  const changes = lane.changedFiles
    .map((file) => `${file.path}|${file.changeKind}|${file.committed}|${file.uncommitted}`)
    .join("\n");
  return `${lane.headCommit}:${lane.hasUncommittedChanges}:${hash(changes)}`;
}

export function laneFileKey(repositoryId: string, laneId: string, revision: string, path: string): string {
  return `${repositoryId}\n${laneId}\n${revision}\n${path}`;
}

export function revisionFileKey(repositoryId: string, kind: RevisionKind, sha: string, path: string): string {
  return `${repositoryId}\n${kind}\n${sha}\n${path}`;
}

export function getCachedLaneFile(key: string): DiffFileContent | undefined {
  const file = files.get(key);
  if (file) {
    files.delete(key);
    files.set(key, file);
  }

  return file;
}

export function cacheLaneFile(key: string, file: DiffFileContent): void {
  files.delete(key);
  files.set(key, file);
  while (files.size > MAX_FILES) {
    const oldest = files.keys().next().value;
    if (oldest === undefined) {
      return;
    }

    files.delete(oldest);
  }
}

export function clearLaneFileCache(): void {
  files.clear();
}

function hash(value: string): string {
  let result = 5381;
  for (let index = 0; index < value.length; index++) {
    result = ((result << 5) + result + value.charCodeAt(index)) | 0;
  }

  return (result >>> 0).toString(36);
}
