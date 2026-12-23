import { fireEvent, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { LaneHistory, LaneRevisionFile } from "../../api/types/radar";
import { radarStore } from "../../state/stores";
import { connectFakeHost, type FakeResponse } from "../../test/fakeHost";
import { lane, snapshot } from "../../test/fixtures";
import { clearLaneFileCache } from "./laneFileCache";
import { RevisionDiffView } from "./RevisionDiffView";

vi.mock("./MonacoDiff", () => ({
  default: ({ path, original, modified }: { path: string; original: string; modified: string }) => (
    <div role="region" aria-label={`Changes in ${path}`}>
      <pre>{original}</pre>
      <pre>{modified}</pre>
    </div>
  )
}));

const commitSha = "a1b2c3d".padEnd(40, "0");
const stashSha = "5".repeat(40);

const history: LaneHistory = {
  repositoryId: "repo-1",
  laneId: "lane-1",
  commits: [
    {
      sha: commitSha,
      subject: "Fix login",
      author: "dev",
      committedAt: "2026-11-23T10:00:00Z",
      files: [
        { path: "src/auth.ts", changeKind: "Modified" },
        { path: "src/new.ts", changeKind: "Added" }
      ]
    }
  ],
  hasMoreCommits: false,
  uncommitted: [],
  stashes: [
    {
      reference: "stash@{0}",
      sha: stashSha,
      message: "parked idea",
      createdAt: "2026-11-23T09:00:00Z",
      files: [{ path: "notes.txt", changeKind: "Added" }]
    }
  ]
};

function revisionFile(sha: string, path: string): LaneRevisionFile {
  return {
    repositoryId: "repo-1",
    laneId: "lane-1",
    path,
    commit: sha,
    parentCommit: null,
    original: `before ${path}`,
    modified: `after ${path}`,
    isBinary: false,
    isTooLarge: false
  };
}

function fileRoute(sha: string) {
  return (_init: RequestInit | undefined, url: URL): FakeResponse => ({
    body: revisionFile(sha, url.searchParams.get("path") ?? "")
  });
}

function fileRequests(fetcher: ReturnType<typeof connectFakeHost>) {
  return fetcher.mock.calls
    .map(([input]) => new URL(String(input)))
    .filter((url) => url.pathname.endsWith("/file"))
    .map((url) => `${url.pathname.split("/")[6]}:${url.searchParams.get("path")}`);
}

describe("RevisionDiffView", () => {
  beforeEach(() => {
    radarStore.set({ "repo-1": snapshot({ lanes: [lane({ id: "lane-1", name: "login" })] }) });
    clearLaneFileCache();
    window.location.hash = "";
  });

  it("render_should_title_commit_and_show_its_files_and_first_diff", async () => {
    const fetcher = connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/history": { body: history },
      [`GET /api/repos/repo-1/lanes/lane-1/commits/${commitSha}/file`]: fileRoute(commitSha)
    });

    render(<RevisionDiffView repositoryId="repo-1" laneId="lane-1" kind="commit" sha={commitSha} path={null} />);

    expect(await screen.findByText("Commit a1b2c3d · Fix login")).toBeInTheDocument();
    expect(await screen.findByRole("region", { name: "Changes in src/auth.ts" })).toBeInTheDocument();
    expect(screen.getByText("after src/auth.ts")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /src\/new\.ts/ })).toBeInTheDocument();
    expect(fileRequests(fetcher)).toEqual(["commits:src/auth.ts"]);
  });

  it("render_should_title_stash_and_load_from_stash_route", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/history": { body: history },
      [`GET /api/repos/repo-1/lanes/lane-1/stashes/${stashSha}/file`]: fileRoute(stashSha)
    });

    render(<RevisionDiffView repositoryId="repo-1" laneId="lane-1" kind="stash" sha={stashSha} path="notes.txt" />);

    expect(await screen.findByText("Stash · parked idea")).toBeInTheDocument();
    expect(await screen.findByRole("region", { name: "Changes in notes.txt" })).toBeInTheDocument();
  });

  it("click_should_navigate_within_the_same_commit", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/history": { body: history },
      [`GET /api/repos/repo-1/lanes/lane-1/commits/${commitSha}/file`]: fileRoute(commitSha)
    });

    render(<RevisionDiffView repositoryId="repo-1" laneId="lane-1" kind="commit" sha={commitSha} path={null} />);
    fireEvent.click(await screen.findByRole("button", { name: /src\/new\.ts/ }));

    expect(window.location.hash).toBe(`#/repositories/repo-1/lanes/lane-1/commit/${commitSha}?path=src%2Fnew.ts`);
  });

  it("rerender_back_to_loaded_file_should_use_cache_without_request", async () => {
    const fetcher = connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/history": { body: history },
      [`GET /api/repos/repo-1/lanes/lane-1/commits/${commitSha}/file`]: fileRoute(commitSha)
    });

    const { rerender } = render(
      <RevisionDiffView repositoryId="repo-1" laneId="lane-1" kind="commit" sha={commitSha} path="src/auth.ts" />
    );
    await screen.findByRole("region", { name: "Changes in src/auth.ts" });
    rerender(<RevisionDiffView repositoryId="repo-1" laneId="lane-1" kind="commit" sha={commitSha} path="src/new.ts" />);
    await screen.findByRole("region", { name: "Changes in src/new.ts" });
    rerender(<RevisionDiffView repositoryId="repo-1" laneId="lane-1" kind="commit" sha={commitSha} path="src/auth.ts" />);

    expect(screen.getByRole("region", { name: "Changes in src/auth.ts" })).toBeInTheDocument();
    expect(fileRequests(fetcher)).toEqual(["commits:src/auth.ts", "commits:src/new.ts"]);
  });

  it("render_should_explain_when_stash_is_gone", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/history": { body: { ...history, stashes: [] } }
    });

    render(<RevisionDiffView repositoryId="repo-1" laneId="lane-1" kind="stash" sha={stashSha} path={null} />);

    expect(await screen.findByText("This stash is gone")).toBeInTheDocument();
    fireEvent.click(screen.getAllByRole("button", { name: "Whole lane diff" }).at(-1)!);
    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-1?view=diff");
  });

  it("whole_lane_should_open_the_lane_diff", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/history": { body: history },
      [`GET /api/repos/repo-1/lanes/lane-1/commits/${commitSha}/file`]: fileRoute(commitSha)
    });

    render(<RevisionDiffView repositoryId="repo-1" laneId="lane-1" kind="commit" sha={commitSha} path={null} />);
    fireEvent.click(screen.getByRole("button", { name: "Whole lane diff" }));

    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-1?view=diff");
  });

  it("render_should_leave_the_header_to_the_lane", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/history": { body: { ...history, stashes: [] } }
    });

    render(<RevisionDiffView repositoryId="repo-1" laneId="lane-1" kind="stash" sha={stashSha} path={null} />);
    await screen.findByText("This stash is gone");

    expect(document.querySelector("[data-slot=topbar]")).toBeNull();
    expect(screen.queryByRole("button", { name: "Back to repository" })).not.toBeInTheDocument();
  });
});
