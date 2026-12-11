import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { busyTaskDelayMs, busyTaskMinimumMs, busyTasksStore, runBusyTask } from "./busyTask";

const task = { title: "Adding api…", body: "Reading the repository and mapping its lanes." };

function deferred() {
  let resolve: () => void = () => {};
  let reject: (error: Error) => void = () => {};
  const promise = new Promise<void>((done, fail) => {
    resolve = done;
    reject = fail;
  });
  return { promise, resolve, reject };
}

describe("runBusyTask", () => {
  beforeEach(() => {
    vi.useFakeTimers();
    busyTasksStore.set([]);
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it("shows_nothing_for_work_that_finishes_quickly", async () => {
    const work = deferred();
    const running = runBusyTask(task, () => work.promise);

    await vi.advanceTimersByTimeAsync(busyTaskDelayMs - 1);
    work.resolve();
    await running;
    await vi.advanceTimersByTimeAsync(busyTaskDelayMs);

    expect(busyTasksStore.get()).toEqual([]);
  });

  it("shows_slow_work_and_keeps_it_visible_for_the_minimum_time", async () => {
    const work = deferred();
    let finished = false;
    const running = runBusyTask(task, () => work.promise).then(() => (finished = true));

    await vi.advanceTimersByTimeAsync(busyTaskDelayMs);
    expect(busyTasksStore.get()).toEqual([task]);

    work.resolve();
    await vi.advanceTimersByTimeAsync(busyTaskMinimumMs - 1);
    expect(busyTasksStore.get()).toEqual([task]);
    expect(finished).toBe(false);

    await vi.advanceTimersByTimeAsync(1);
    await running;
    expect(busyTasksStore.get()).toEqual([]);
  });

  it("closes_the_overlay_and_passes_the_error_on_when_the_work_fails", async () => {
    const work = deferred();
    const running = runBusyTask(task, () => work.promise);
    const outcome = running.catch((error: Error) => error.message);

    await vi.advanceTimersByTimeAsync(busyTaskDelayMs + busyTaskMinimumMs);
    work.reject(new Error("Not a git repository"));
    await vi.advanceTimersByTimeAsync(0);

    expect(await outcome).toBe("Not a git repository");
    expect(busyTasksStore.get()).toEqual([]);
  });
});
