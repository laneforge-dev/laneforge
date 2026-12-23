import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { toast } from "sonner";
import { repositoriesStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { removeRepositoryWithUndo, removeUndoWindowMs } from "./removeRepository";

const web = { id: "repo-1", name: "web-app", path: "/code/web-app", baseBranch: "main", mainLaneId: "main-1", registeredAt: "" };
const api = { id: "repo-2", name: "api", path: "/code/api", baseBranch: "main", mainLaneId: "main-2", registeredAt: "" };

function deleteCalls(fetcher: ReturnType<typeof connectFakeHost>) {
  return fetcher.mock.calls.filter(([, init]) => init?.method === "DELETE");
}

describe("removeRepositoryWithUndo", () => {
  beforeEach(() => {
    vi.useFakeTimers();
    repositoriesStore.set([web, api]);
    window.location.hash = "#/repositories/repo-1";
  });

  afterEach(() => {
    vi.useRealTimers();
    vi.restoreAllMocks();
    repositoriesStore.set([]);
  });

  it("hides_the_repository_at_once_and_removes_it_after_the_undo_window", async () => {
    const fetcher = connectFakeHost({ "DELETE /api/repos/repo-1": { status: 204 } });
    const success = vi.spyOn(toast, "success");

    removeRepositoryWithUndo(web);

    expect(repositoriesStore.get()).toEqual([api]);
    expect(window.location.hash).toBe("#/repositories");
    expect(success).toHaveBeenCalledWith("web-app removed", expect.objectContaining({ duration: removeUndoWindowMs, action: expect.objectContaining({ label: "Undo" }) }));
    expect(deleteCalls(fetcher)).toHaveLength(0);

    await vi.advanceTimersByTimeAsync(removeUndoWindowMs);

    expect(deleteCalls(fetcher)).toHaveLength(1);
  });

  it("undo_brings_the_repository_back_in_place_and_removes_nothing", async () => {
    const fetcher = connectFakeHost({ "DELETE /api/repos/repo-1": { status: 204 } });
    const success = vi.spyOn(toast, "success");

    removeRepositoryWithUndo(web);
    const options = success.mock.calls[0][1] as unknown as { action: { onClick: () => void } };
    options.action.onClick();
    await vi.advanceTimersByTimeAsync(removeUndoWindowMs);

    expect(repositoriesStore.get()).toEqual([web, api]);
    expect(deleteCalls(fetcher)).toHaveLength(0);
  });
});
