export function repositoryLaneKey(repositoryId: string, laneId: string): string {
  return `${repositoryId}/${laneId}`;
}

export function withKey(current: ReadonlySet<string>, key: string, present: boolean): ReadonlySet<string> {
  if (current.has(key) === present) {
    return current;
  }

  const next = new Set(current);
  if (present) {
    next.add(key);
  } else {
    next.delete(key);
  }
  return next;
}
