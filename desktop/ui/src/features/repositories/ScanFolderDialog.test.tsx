import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { ApiClient } from "../../api/apiClient";
import type { DiscoverRepositoriesResponse } from "../../api/types/repositories";
import { hostStore, radarStore, repositoriesStore, uiStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { snapshot } from "../../test/fixtures";
import { ScanFolderDialog } from "./ScanFolderDialog";

const recent = new Date().toISOString();
const registered = { id: "repo-1", name: "chatly", path: "/code/chatly", baseBranch: "main", mainLaneId: "main-repo-1", registeredAt: "" };

const discovered: DiscoverRepositoriesResponse = {
  path: "/code",
  maxDepth: 3,
  repositories: [
    { path: "/code/api", name: "api", relativePath: "api", branch: "main", lastCommitAt: recent, baseBranch: "main", repositoryId: null },
    { path: "/code/chatly", name: "chatly", relativePath: "chatly", branch: "main", lastCommitAt: recent, baseBranch: "main", repositoryId: "repo-1" },
    { path: "/code/empty", name: "empty", relativePath: "empty", branch: "main", lastCommitAt: null, baseBranch: null, repositoryId: null },
    { path: "/code/tools/cli", name: "cli", relativePath: "tools/cli", branch: null, lastCommitAt: recent, baseBranch: "trunk", repositoryId: null }
  ]
};

function postedPaths(fetcher: ReturnType<typeof connectFakeHost>): string[] {
  return fetcher.mock.calls
    .filter(([url, init]) => new URL(String(url)).pathname === "/api/repos" && init?.method === "POST")
    .map(([, init]) => (JSON.parse(String(init?.body)) as { path: string }).path);
}

function pendingHost() {
  const signals: AbortSignal[] = [];
  const fetcher = vi.fn(
    (_input: string | URL | Request, init?: RequestInit) =>
      new Promise<Response>((_resolve, reject) => {
        const signal = init!.signal!;
        signals.push(signal);
        signal.addEventListener("abort", () => reject(new DOMException("Aborted", "AbortError")));
      })
  );
  hostStore.set({ kind: "connected", client: new ApiClient({ port: 4000, token: "test" }, fetcher as unknown as typeof fetch), streamConnected: true });
  return { fetcher, signals };
}

describe("ScanFolderDialog", () => {
  beforeEach(() => {
    repositoriesStore.set([registered]);
    radarStore.set({});
    uiStore.set({ newLane: null, importSessions: null, scanFolder: { path: "/code" }, initializeGit: null, commandMenuOpen: false, sidebarHidden: false });
    window.location.hash = "";
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it("preselects_new_repositories_and_focuses_the_search", async () => {
    connectFakeHost({ "GET /api/repos/discover": { body: discovered } });
    render(<ScanFolderDialog />);

    const list = await screen.findByRole("region", { name: "Repositories in code" });

    expect(within(list).getByRole("checkbox", { name: "Select api" })).toBeChecked();
    expect(within(list).getByRole("checkbox", { name: "Select cli" })).toBeChecked();
    expect(within(list).getByRole("checkbox", { name: "Select empty" })).not.toBeChecked();
    expect(screen.getByRole("button", { name: "Add 2 repositories" })).toBeEnabled();
    await waitFor(() => expect(screen.getByRole("searchbox", { name: "Search repositories" })).toHaveFocus());
  });

  it("lists_repositories_with_branch_and_disables_registered_and_empty_ones", async () => {
    const fetcher = connectFakeHost({ "GET /api/repos/discover": { body: discovered } });
    render(<ScanFolderDialog />);

    const list = await screen.findByRole("region", { name: "Repositories in code" });
    expect(new URL(String(fetcher.mock.calls[0][0])).searchParams.get("path")).toBe("/code");
    expect(within(list).getByRole("checkbox", { name: "Select chatly" })).toBeChecked();
    expect(within(list).getByRole("checkbox", { name: "Select chatly" })).toBeDisabled();
    expect(within(list).getByText("Added")).toBeInTheDocument();
    expect(within(list).getByRole("checkbox", { name: "Select empty" })).toBeDisabled();
    expect(within(list).getByText("No commits")).toBeInTheDocument();
    expect(within(list).getByText("tools/cli")).toBeInTheDocument();
    expect(within(list).getByText("no branch")).toBeInTheDocument();
    expect(screen.getByText("4 repositories · 1 already added")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Add 2 repositories" })).toBeEnabled();

    await userEvent.click(within(list).getByRole("checkbox", { name: "Select all repositories" }));

    expect(within(list).getByRole("checkbox", { name: "Select api" })).not.toBeChecked();
    expect(within(list).getByRole("checkbox", { name: "Select cli" })).not.toBeChecked();
    expect(screen.getByRole("button", { name: "Add repositories" })).toBeDisabled();
  });

  it("filters_by_search", async () => {
    connectFakeHost({ "GET /api/repos/discover": { body: discovered } });
    render(<ScanFolderDialog />);

    await userEvent.type(await screen.findByRole("searchbox", { name: "Search repositories" }), "tools");

    const list = screen.getByRole("region", { name: "Repositories in code" });
    expect(within(list).getAllByRole("listitem")).toHaveLength(1);
    expect(within(list).getByText("cli")).toBeInTheDocument();
  });

  it("registers_the_selected_repositories_one_by_one_and_opens_the_added_one", async () => {
    const added = { ...registered, id: "repo-2", name: "api", path: "/code/api" };
    const fetcher = connectFakeHost({
      "GET /api/repos/discover": { body: discovered },
      "POST /api/repos": { status: 201, body: added },
      "GET /api/repos/repo-2/radar": { body: snapshot({ repositoryId: "repo-2" }) }
    });
    render(<ScanFolderDialog />);

    await userEvent.click(await screen.findByRole("checkbox", { name: "Select cli" }));
    await userEvent.click(screen.getByRole("button", { name: "Add 1 repository" }));

    await waitFor(() => expect(window.location.hash).toBe("#/repositories/repo-2"));
    expect(postedPaths(fetcher)).toEqual(["/code/api"]);
    expect(repositoriesStore.get().map((repository) => repository.id)).toEqual(["repo-2", "repo-1"]);
    expect(uiStore.get().scanFolder).toBeNull();
  });

  it("keeps_the_dialog_open_when_every_repository_fails", async () => {
    const fetcher = connectFakeHost({
      "GET /api/repos/discover": { body: discovered },
      "POST /api/repos": { status: 400, body: { title: "Base branch not found", detail: "No base branch" } }
    });
    render(<ScanFolderDialog />);

    await userEvent.click(await screen.findByRole("button", { name: "Add 2 repositories" }));

    await waitFor(() => expect(postedPaths(fetcher)).toEqual(["/code/api", "/code/tools/cli"]));
    await waitFor(() => expect(screen.getByRole("button", { name: "Add 2 repositories" })).toBeEnabled());
    expect(uiStore.get().scanFolder).toEqual({ path: "/code" });
    expect(window.location.hash).toBe("");
  });

  it("cancels_a_running_scan_and_scans_again", async () => {
    const { fetcher, signals } = pendingHost();
    render(<ScanFolderDialog />);

    expect(await screen.findByText("Scanning code…")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Choose another folder…" })).toBeEnabled();
    await userEvent.click(screen.getByRole("button", { name: "Cancel scan" }));

    expect(signals[0].aborted).toBe(true);
    expect(screen.getByText("Scan canceled.")).toBeInTheDocument();

    await userEvent.click(screen.getByRole("button", { name: "Scan again" }));

    expect(await screen.findByText("Scanning code…")).toBeInTheDocument();
    expect(fetcher).toHaveBeenCalledTimes(2);
    expect(signals[1].aborted).toBe(false);
  });

  it("aborts_the_scan_when_the_dialog_closes", async () => {
    const { signals } = pendingHost();
    render(<ScanFolderDialog />);

    await screen.findByText("Scanning code…");
    await userEvent.click(screen.getByRole("button", { name: "Cancel" }));

    await waitFor(() => expect(signals[0].aborted).toBe(true));
    expect(uiStore.get().scanFolder).toBeNull();
  });

  it("shows_the_host_error_when_the_folder_is_missing", async () => {
    connectFakeHost({ "GET /api/repos/discover": { status: 400, body: { title: "Folder not found", detail: "The folder '/code' does not exist." } } });
    render(<ScanFolderDialog />);

    expect(await screen.findByRole("alert")).toHaveTextContent(/does not exist|Folder not found/);
  });
});
