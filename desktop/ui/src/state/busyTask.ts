import { createStore } from "./createStore";

export interface BusyTask {
  title: string;
  body: string;
}

export const busyTaskDelayMs = 200;
export const busyTaskMinimumMs = 400;

export const busyTasksStore = createStore<BusyTask[]>([]);

export async function runBusyTask<T>(task: BusyTask, work: () => Promise<T>): Promise<T> {
  const entry = { ...task };
  let shownAt: number | null = null;
  const timer = setTimeout(() => {
    shownAt = Date.now();
    busyTasksStore.set((current) => [...current, entry]);
  }, busyTaskDelayMs);

  try {
    return await work();
  } finally {
    clearTimeout(timer);
    if (shownAt !== null) {
      const remaining = busyTaskMinimumMs - (Date.now() - shownAt);
      if (remaining > 0) {
        await new Promise((resolve) => setTimeout(resolve, remaining));
      }
      busyTasksStore.set((current) => current.filter((candidate) => candidate !== entry));
    }
  }
}
