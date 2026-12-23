import { beforeEach, describe, expect, it, vi } from "vitest";
import type { ApiClient } from "../api/apiClient";
import type { RadarSnapshot } from "../api/types/radar";
import type { Repository } from "../api/types/repositories";
import { refreshRepositories } from "./actions";
import * as stores from "./stores";

function repository(id: string): Repository {
  return { id, name: id, path: `/repos/${id}`, baseBranch: "main", mainLaneId: "main", registeredAt: "2026-12-01T00:00:00Z" } as Repository;
}

function radar(repositoryId: string): RadarSnapshot {
  return { repositoryId, baseBranch: "main", baseCommit: "a", lanes: [], overlaps: [], error: null, analyzedAt: "2026-12-01T00:00:00Z" } as unknown as RadarSnapshot;
}

describe("refreshRepositories", () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    stores.repositoriesStore.set([]);
    stores.radarStore.set({});
  });

  it("keeps_the_other_radars_when_one_fails", async () => {
    vi.spyOn(stores, "requireClient").mockReturnValue({
      getRepositories: async () => [repository("ok"), repository("broken")],
      getRadar: async (id: string) => {
        if (id === "broken") {
          throw new Error("radar failed");
        }
        return radar(id);
      }
    } as unknown as ApiClient);

    await expect(refreshRepositories()).resolves.toBeUndefined();

    expect(stores.repositoriesStore.get().map((entry) => entry.id)).toEqual(["ok", "broken"]);
    expect(Object.keys(stores.radarStore.get())).toEqual(["ok"]);
  });

  it("drops_radars_of_repositories_that_are_gone", async () => {
    stores.radarStore.set({ gone: radar("gone"), kept: radar("kept") });
    vi.spyOn(stores, "requireClient").mockReturnValue({
      getRepositories: async () => [repository("kept")],
      getRadar: () => new Promise<RadarSnapshot>(() => undefined)
    } as unknown as ApiClient);

    void refreshRepositories();
    await vi.waitFor(() => expect(Object.keys(stores.radarStore.get())).toEqual(["kept"]));
  });

  it("leaves_connections_free_for_other_requests_while_it_loads_many_radars", async () => {
    const ids = Array.from({ length: 12 }, (_, index) => `repo-${index}`);
    let running = 0;
    let highest = 0;
    vi.spyOn(stores, "requireClient").mockReturnValue({
      getRepositories: async () => ids.map(repository),
      getRadar: async (id: string) => {
        running += 1;
        highest = Math.max(highest, running);
        await new Promise((resolve) => setTimeout(resolve, 1));
        running -= 1;
        return radar(id);
      }
    } as unknown as ApiClient);

    await refreshRepositories();

    expect(highest).toBeLessThanOrEqual(3);
    expect(Object.keys(stores.radarStore.get()).sort()).toEqual([...ids].sort());
  });
});
