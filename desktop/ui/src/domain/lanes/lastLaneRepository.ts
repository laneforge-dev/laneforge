const storageKey = "laneforge.newLane.lastRepository";

export function lastLaneRepository(): string | null {
  try {
    return window.localStorage.getItem(storageKey);
  } catch {
    return null;
  }
}

export function rememberLaneRepository(repositoryId: string): void {
  try {
    window.localStorage.setItem(storageKey, repositoryId);
  } catch {
    return;
  }
}
