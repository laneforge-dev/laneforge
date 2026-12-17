import { afterEach, describe, expect, it, vi } from "vitest";
import { radarStore, repositoriesStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { snapshot } from "../../test/fixtures";
import { addRepositoryFromPicker } from "./addRepository";

const repository = { id: "repo-9", name: "api", path: "/code/api", baseBranch: "main", mainLaneId: "main-repo-9", registeredAt: "" };

describe("addRepositoryFromPicker", () => {
  afterEach(() => {
    vi.restoreAllMocks();
    repositoriesStore.set([]);
    radarStore.set({});
  });

  it("opens_the_radar_of_the_added_repository", async () => {
    vi.spyOn(window, "prompt").mockReturnValue("/code/api");
    connectFakeHost({
      "POST /api/repos": { body: repository },
      "GET /api/repos/repo-9/radar": { body: snapshot({ repositoryId: "repo-9" }) }
    });

    await addRepositoryFromPicker();

    expect(repositoriesStore.get()).toEqual([repository]);
    expect(radarStore.get()["repo-9"]).toBeDefined();
    expect(window.location.hash).toBe("#/repositories/repo-9");
  });

  it("stays_on_the_page_when_the_folder_is_not_a_repository", async () => {
    vi.spyOn(window, "prompt").mockReturnValue("/tmp/notes");
    window.location.hash = "#/settings";
    connectFakeHost({ "POST /api/repos": { status: 400, body: { title: "Not a git repository" } } });

    await addRepositoryFromPicker();

    expect(repositoriesStore.get()).toEqual([]);
    expect(window.location.hash).toBe("#/settings");
  });
});
