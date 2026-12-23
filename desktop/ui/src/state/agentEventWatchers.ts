const watchers = new Map<string, number>();

export function watchAgentEvents(sessionId: string): () => void {
  watchers.set(sessionId, (watchers.get(sessionId) ?? 0) + 1);
  let released = false;
  return () => {
    if (released) {
      return;
    }

    released = true;
    const remaining = (watchers.get(sessionId) ?? 1) - 1;
    if (remaining <= 0) {
      watchers.delete(sessionId);
    } else {
      watchers.set(sessionId, remaining);
    }
  };
}

export function isWatchingAgentEvents(sessionId: string): boolean {
  return watchers.has(sessionId);
}
