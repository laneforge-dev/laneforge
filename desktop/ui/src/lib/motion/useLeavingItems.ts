import { useEffect, useState } from "react";
import { canAnimate } from "./reducedMotion";
import { motionDuration } from "./tokens";

export interface PresentItem<T> {
  item: T;
  leaving: boolean;
}

interface Snapshot<T> {
  items: readonly T[];
  signature: string;
}

interface Leaving<T> {
  key: string;
  item: T;
  index: number;
}

export function useLeavingItems<T>(items: readonly T[], keyOf: (item: T) => string): PresentItem<T>[] {
  const signature = items.map(keyOf).join("\n");
  const [snapshot, setSnapshot] = useState<Snapshot<T>>({ items, signature });
  const [leaving, setLeaving] = useState<Leaving<T>[]>([]);

  if (snapshot.signature !== signature) {
    const present = new Set(items.map(keyOf));
    const stillLeaving = leaving.filter((entry) => !present.has(entry.key));
    const removed = canAnimate()
      ? snapshot.items.flatMap((item, index) => (present.has(keyOf(item)) ? [] : [{ key: keyOf(item), item, index }]))
      : [];
    setSnapshot({ items, signature });
    setLeaving([...stillLeaving.filter((entry) => !removed.some((next) => next.key === entry.key)), ...removed]);
  }

  useEffect(() => {
    if (leaving.length === 0) {
      return;
    }
    const timer = window.setTimeout(() => setLeaving([]), motionDuration.fast);
    return () => window.clearTimeout(timer);
  }, [leaving]);

  const result: PresentItem<T>[] = items.map((item) => ({ item, leaving: false }));
  for (const entry of [...leaving].sort((a, b) => a.index - b.index)) {
    result.splice(Math.min(entry.index, result.length), 0, { item: entry.item, leaving: true });
  }
  return result;
}
