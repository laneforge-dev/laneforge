import { afterEach, describe, expect, it, vi } from "vitest";
import { toast } from "sonner";
import { radarStore, repositoriesStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { snapshot } from "../../test/fixtures";
import { addRepositoryFromPicker } from "./addRepository";
import { answerFolderPaths } from "../../test/folderPath";

const repository = { id: "repo-9", name: "api", path: "/code/api", baseBranch: "main", mainLaneId: "main-repo-9", registeredAt: "" };

describe("addRepositoryFromPicker", () => {
  afterEach(() => {
    vi.restoreAllMocks();
    repositoriesStore.set([]);
    radarStore.set({});
  });

  it("opens_the_radar_of_the_added_repository", async () => {
    answerFolderPaths("/code/api");
    connectFakeHost({
      "POST /api/repos": { body: repository },
      "GET /api/repos/repo-9/radar": { body: snapshot({ repositoryId: "repo-9" }) }
    });

    await addRepositoryFromPicker();

    expect(repositoriesStore.get()).toEqual([repository]);
    expect(radarStore.get()["repo-9"]).toBeDefined();
    expect(window.location.hash).toBe("#/repositories/repo-9");
  });

  it("says_so_when_the_folder_is_already_added", async () => {
    answerFolderPaths("/code/api");
    const info = vi.spyOn(toast, "info");
    repositoriesStore.set([repository]);
    connectFakeHost({
      "POST /api/repos": { body: repository },
      "GET /api/repos/repo-9/radar": { body: snapshot({ repositoryId: "repo-9" }) }
    });

    await addRepositoryFromPicker();

    expect(info).toHaveBeenCalledWith("api is already added. Showing it.");
    expect(window.location.hash).toBe("#/repositories/repo-9");
  });

  it("stays_on_the_page_when_the_folder_is_not_a_repository", async () => {
    answerFolderPaths("/tmp/notes");
    window.location.hash = "#/settings";
    connectFakeHost({ "POST /api/repos": { status: 400, body: { title: "Not a git repository" } } });

    await addRepositoryFromPicker();

    expect(repositoriesStore.get()).toEqual([]);
    expect(window.location.hash).toBe("#/settings");
  });

  it("asks_for_an_absolute_path_without_calling_the_host", async () => {
    answerFolderPaths("relative/path");
    const error = vi.spyOn(toast, "error");
    let calls = 0;
    connectFakeHost({ "POST /api/repos": () => ((calls += 1), { body: repository }) });

    await addRepositoryFromPicker();

    expect(calls).toBe(0);
    expect(error).toHaveBeenCalledWith("Enter an absolute folder path.", { id: "add-repository-error" });
  });

  it("maps_the_hosts_absolute_path_field_error_to_the_same_copy", async () => {
    answerFolderPaths("/code/api");
    const error = vi.spyOn(toast, "error");
    connectFakeHost({
      "POST /api/repos": {
        status: 400,
        body: {
          title: "Validation failed",
          detail: "Some fields are invalid. Fix them, then try again.",
          errorCode: "Validation.Failed",
          fieldErrors: [{ field: "Path", code: "Validation.PathNotAbsolute", text: "Path must be an absolute path.", values: {} }]
        }
      }
    });

    await addRepositoryFromPicker();

    expect(error).toHaveBeenCalledWith("Enter an absolute folder path.", { id: "add-repository-error" });
  });

  it("shows_one_toast_naming_the_missing_folder_and_replaces_an_earlier_error", async () => {
    const prompt = answerFolderPaths("relative");
    const error = vi.spyOn(toast, "error");
    const dismiss = vi.spyOn(toast, "dismiss");
    connectFakeHost({
      "POST /api/repos": {
        status: 400,
        body: { title: "Repository folder not found", detail: "Folder '/does/not/exist' does not exist.", errorCode: "Repository.PathNotFound", values: { path: "/does/not/exist" } }
      }
    });
    await addRepositoryFromPicker();
    prompt.mockReturnValue("/does/not/exist");

    await addRepositoryFromPicker();

    expect(dismiss).toHaveBeenCalledWith("add-repository-error");
    expect(error).toHaveBeenLastCalledWith("Folder '/does/not/exist' does not exist.", { id: "add-repository-error" });
    expect(new Set(error.mock.calls.map((call) => (call[1] as { id: string }).id))).toEqual(new Set(["add-repository-error"]));
  });
});
