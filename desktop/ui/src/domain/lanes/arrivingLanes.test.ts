import { afterEach, describe, expect, it, vi } from "vitest";
import { radarStore } from "../../state/stores";
import { lane, snapshot } from "../../test/fixtures";
import { arrivingLanesStore, laneArrival } from "./arrivingLanes";

describe("laneArrival", () => {
  afterEach(() => {
    vi.useRealTimers();
    radarStore.set({});
    arrivingLanesStore.set(new Set());
  });

  it("marks_an_unknown_lane_as_arriving_until_the_lane_list_has_it", async () => {
    radarStore.set({ "repo-1": snapshot({ repositoryId: "repo-1", lanes: [] }) });

    const arrival = laneArrival("repo-1", "lane-new");
    expect(arrivingLanesStore.get().has("repo-1/lane-new")).toBe(true);
    radarStore.set({ "repo-1": snapshot({ repositoryId: "repo-1", lanes: [lane({ id: "lane-new", repositoryId: "repo-1" })] }) });

    await arrival;
    expect(arrivingLanesStore.get().size).toBe(0);
  });

  it("does_not_mark_a_known_lane", async () => {
    radarStore.set({ "repo-1": snapshot({ repositoryId: "repo-1", lanes: [lane({ id: "lane-new", repositoryId: "repo-1" })] }) });

    const arrival = laneArrival("repo-1", "lane-new");

    expect(arrivingLanesStore.get().size).toBe(0);
    await arrival;
  });

  it("gives_up_when_the_lane_never_arrives", async () => {
    vi.useFakeTimers();
    const arrival = laneArrival("repo-1", "lane-new", 1000);

    await vi.advanceTimersByTimeAsync(1000);
    await arrival;

    expect(arrivingLanesStore.get().size).toBe(0);
  });
});
