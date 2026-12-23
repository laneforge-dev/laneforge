import { act, fireEvent, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { ChangedFile, LaneDiff, LaneFile } from "../../api/types/radar";
import { radarStore } from "../../state/stores";
import { connectFakeHost, type FakeResponse } from "../../test/fakeHost";
import { changedFile, lane, snapshot } from "../../test/fixtures";
import { DiffView } from "./DiffView";
import { clearLaneFileCache } from "./laneFileCache";

vi.mock("./MonacoDiff", () => ({
  default: ({ path, original, modified, sideBySide }: { path: string; original: string; modified: string; sideBySide?: boolean }) => (
    <div role="region" aria-label={`Changes in ${path}`} data-side-by-side={String(sideBySide ?? true)}>
      <pre>{original}</pre>
      <pre>{modified}</pre>
    </div>
  )
}));

function laneDiff(laneId: string, changedFiles: ChangedFile[]): LaneDiff {
  return {
    repositoryId: "repo-1",
    laneId,
    baseBranch: "main",
    mergeBaseCommit: "c".repeat(40),
    headCommit: "a".repeat(40),
    changedFiles,
  };
}

function laneFile(laneId: string, path: string, overrides: Partial<LaneFile> = {}): LaneFile {
  return {
    repositoryId: "repo-1",
    laneId,
    path,
    mergeBaseCommit: "c".repeat(40),
    original: `old ${laneId} ${path}`,
    modified: `new ${laneId} ${path}`,
    isBinary: false,
    isTooLarge: false,
    ...overrides
  };
}

function fileRoute(laneId: string, overrides: Record<string, FakeResponse> = {}) {
  return (_init: RequestInit | undefined, url: URL): FakeResponse => {
    const path = url.searchParams.get("path") ?? "";
    return overrides[path] ?? { body: laneFile(laneId, path) };
  };
}

function fileRequests(fetcher: ReturnType<typeof connectFakeHost>) {
  return fetcher.mock.calls
    .map(([input]) => new URL(String(input)))
    .filter((url) => url.pathname.endsWith("/file"))
    .map((url) => `${url.pathname.split("/")[5]}:${url.searchParams.get("path")}`);
}

const twoFiles = [changedFile("src/app.ts"), changedFile("src/new.ts", "Added")];

describe("DiffView", () => {
  beforeEach(() => {
    radarStore.set({});
    clearLaneFileCache();
  });

  it("render_should_show_loading_until_diff_arrives", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", twoFiles) },
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1")
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path={null} />);

    expect(screen.getByText("Loading the diff for lane-1…")).toBeInTheDocument();
    expect(await screen.findByRole("list", { name: "Changed files" })).toBeInTheDocument();
    expect(screen.queryByText("Loading the diff for lane-1…")).not.toBeInTheDocument();
  });

  it("render_should_request_the_first_radar_file_while_the_diff_loads", async () => {
    radarStore.set({ "repo-1": snapshot({ lanes: [lane({ id: "lane-1", changedFiles: twoFiles })] }) });
    const fetcher = connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", twoFiles) },
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1")
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path={null} />);

    expect(fileRequests(fetcher)).toEqual(["lane-1:src/app.ts"]);
    expect(await screen.findByRole("region", { name: "Changes in src/app.ts" })).toBeInTheDocument();
    expect(fileRequests(fetcher)).toEqual(["lane-1:src/app.ts"]);
  });

  it("render_should_show_empty_state_for_lane_without_changes", async () => {
    const fetcher = connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", []) }
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path={null} />);

    expect(await screen.findByText("No changes yet")).toBeInTheDocument();
    expect(screen.getByText("This lane matches main. Edits show up here as the agent works.")).toBeInTheDocument();
    expect(screen.queryByRole("list", { name: "Changed files" })).not.toBeInTheDocument();
    expect(fileRequests(fetcher)).toEqual([]);
  });

  it("render_should_name_the_lane_while_loading_and_show_the_merge_base", async () => {
    radarStore.set({ "repo-1": snapshot({ lanes: [lane({ id: "lane-1", name: "login" })] }) });
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", twoFiles) },
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1")
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path={null} />);

    expect(screen.getByText("Loading the diff for login…")).toBeInTheDocument();
    expect(await screen.findByText(/against main at cccccccc/)).toBeInTheDocument();
  });

  it("render_should_select_first_file_and_show_its_diff_by_default", async () => {
    const fetcher = connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", twoFiles) },
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1")
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path={null} />);

    expect(await screen.findByRole("region", { name: "Changes in src/app.ts" })).toBeInTheDocument();
    expect(screen.getByText("new lane-1 src/app.ts")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /src\/app\.ts/ })).toHaveAttribute("aria-current", "true");
    expect(screen.getByRole("button", { name: /src\/new\.ts/ })).not.toHaveAttribute("aria-current");
    expect(fileRequests(fetcher)).toEqual(["lane-1:src/app.ts"]);
  });

  it("render_should_select_file_from_path", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", twoFiles) },
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1")
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path="src/new.ts" />);

    expect(await screen.findByRole("region", { name: "Changes in src/new.ts" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /src\/new\.ts/ })).toHaveAttribute("aria-current", "true");
  });

  it("render_should_mark_files_that_overlap_with_other_lanes", async () => {
    radarStore.set({
      "repo-1": snapshot({
        overlaps: [
          {
            path: "src/new.ts",
            lanes: [
              { laneId: "lane-1", laneName: "lf/login", changeKind: "Added", committed: true, uncommitted: false },
              { laneId: "lane-2", laneName: "lf/other", changeKind: "Added", committed: true, uncommitted: false }
            ],
            risk: "Low",
            summary: { code: "Radar.Overlap", text: "", values: {} }
          },
          {
            path: "src/app.ts",
            lanes: [
              { laneId: "lane-2", laneName: "lf/other", changeKind: "Modified", committed: true, uncommitted: false },
              { laneId: "lane-3", laneName: "lf/third", changeKind: "Modified", committed: true, uncommitted: false }
            ],
            risk: "Low",
            summary: { code: "Radar.Overlap", text: "", values: {} }
          }
        ]
      })
    });
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", twoFiles) },
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1")
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path={null} />);

    expect(await screen.findByRole("button", { name: /src\/new\.ts, overlaps with another lane/ })).toBeInTheDocument();
    expect(document.querySelectorAll("[data-overlap-mark]")).toHaveLength(1);
  });

  it("click_should_navigate_to_selected_file", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", twoFiles) },
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1")
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path={null} />);
    fireEvent.click(await screen.findByRole("button", { name: /src\/new\.ts/ }));

    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-1?view=diff&path=src%2Fnew.ts");
  });

  it("render_should_leave_the_header_to_the_lane", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", []) }
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path={null} />);
    await screen.findByText("No changes yet");

    expect(document.querySelector("[data-slot=topbar]")).toBeNull();
    expect(screen.queryByRole("button", { name: "Back to repository" })).not.toBeInTheDocument();
  });

  it("empty_state_action_should_open_the_lane_chat", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", []) }
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path={null} />);
    fireEvent.click(await screen.findByRole("button", { name: "Back to chat" }));

    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-1");
  });

  it("file_header_should_name_a_root_file_once", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", [changedFile("README.md")]) },
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1")
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path={null} />);

    const heading = await screen.findByRole("heading", { level: 3 });
    expect(heading.textContent?.match(/README\.md/g)).toHaveLength(1);
  });

  it("file_header_should_show_the_folder_next_to_a_nested_file_name", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", twoFiles) },
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1")
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path={null} />);

    const heading = await screen.findByRole("heading", { level: 3 });
    expect(heading.querySelector("code")).toHaveTextContent("app.ts");
    expect(heading.querySelector("small")).toHaveTextContent(/^src$/);
  });

  it("render_should_sum_line_counts_in_the_subtitle", async () => {
    const counted = [
      { ...changedFile("src/app.ts"), additions: 1200, deletions: 3 },
      { ...changedFile("src/new.ts", "Added"), additions: 4, deletions: 0 }
    ];
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", counted) },
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1")
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path={null} />);

    expect(await screen.findByText(/2 files · against main at cccccccc/)).toBeInTheDocument();
    expect(screen.getByText("+1,204")).toBeInTheDocument();
    expect(screen.getAllByText("−3").length).toBeGreaterThan(0);
  });

  it("render_should_explain_binary_file_instead_of_editor", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", [changedFile("logo.png")]) },
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1", {
        "logo.png": { body: laneFile("lane-1", "logo.png", { isBinary: true, original: null, modified: null }) }
      })
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path={null} />);

    expect(await screen.findByText("Binary file")).toBeInTheDocument();
    expect(screen.queryByRole("region", { name: /Changes in/ })).not.toBeInTheDocument();
  });

  it("render_should_explain_empty_file_instead_of_editor", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", [changedFile("empty.txt")]) },
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1", {
        "empty.txt": { body: laneFile("lane-1", "empty.txt", { original: null, modified: "" }) }
      })
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path={null} />);

    expect(await screen.findByText("Empty file")).toBeInTheDocument();
    expect(screen.queryByRole("region", { name: /Changes in/ })).not.toBeInTheDocument();
  });

  it("render_should_explain_too_large_file_instead_of_editor", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", [changedFile("dump.sql")]) },
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1", {
        "dump.sql": { body: laneFile("lane-1", "dump.sql", { isTooLarge: true, original: null, modified: null }) }
      })
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path={null} />);

    expect(await screen.findByText("File too large")).toBeInTheDocument();
    expect(screen.getByText("Files over 2 MB aren't shown.")).toBeInTheDocument();
    expect(screen.queryByRole("region", { name: /Changes in/ })).not.toBeInTheDocument();
  });

  it("render_should_show_host_error_when_diff_fails", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": {
        status: 404,
        body: { title: "Not found", detail: "Lane lane-1 was not found." }
      }
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path={null} />);

    expect(await screen.findByText("The diff isn't available")).toBeInTheDocument();
    expect(screen.getByText("Lane lane-1 was not found.")).toBeInTheDocument();
    expect(screen.queryByText("Loading the diff for lane-1…")).not.toBeInTheDocument();
  });

  it("render_should_show_host_error_when_file_fails", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", twoFiles) },
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1", {
        "src/app.ts": { status: 500, body: { title: "Git failed", detail: "git show exited with 128." } }
      })
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path={null} />);

    expect(await screen.findByText("This file's diff isn't available")).toBeInTheDocument();
    expect(screen.getByText("git show exited with 128.")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /src\/new\.ts/ })).toBeInTheDocument();
  });

  it("render_with_a_path_no_longer_in_the_lane_should_open_the_first_file", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", twoFiles) },
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1", {
        "src/gone.ts": { status: 404, body: { title: "Not found", detail: "src/gone.ts is not changed in this lane." } }
      })
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path="src/gone.ts" />);

    expect(await screen.findByRole("region", { name: "Changes in src/app.ts" })).toBeInTheDocument();
    expect(screen.queryByText("The diff isn't available")).not.toBeInTheDocument();
    expect(screen.queryByText("This file's diff isn't available")).not.toBeInTheDocument();
  });

  it("render_of_an_added_file_should_show_only_the_new_side", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", twoFiles) },
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1", {
        "src/new.ts": { body: laneFile("lane-1", "src/new.ts", { original: null }) }
      })
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path="src/new.ts" />);

    expect(await screen.findByRole("region", { name: "Changes in src/new.ts" })).toHaveAttribute("data-side-by-side", "false");
  });

  it("rerender_with_other_path_should_load_and_show_that_file", async () => {
    const fetcher = connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", twoFiles) },
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1")
    });

    const { rerender } = render(<DiffView repositoryId="repo-1" laneId="lane-1" path="src/app.ts" />);
    await screen.findByRole("region", { name: "Changes in src/app.ts" });
    rerender(<DiffView repositoryId="repo-1" laneId="lane-1" path="src/new.ts" />);

    expect(await screen.findByRole("region", { name: "Changes in src/new.ts" })).toBeInTheDocument();
    expect(screen.queryByRole("region", { name: "Changes in src/app.ts" })).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: /src\/new\.ts/ })).toHaveAttribute("aria-current", "true");
    expect(fileRequests(fetcher)).toEqual(["lane-1:src/app.ts", "lane-1:src/new.ts"]);
  });

  it("rerender_with_other_lane_should_load_that_lanes_diff", async () => {
    const fetcher = connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", twoFiles) },
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1"),
      "GET /api/repos/repo-1/lanes/lane-2/diff": { body: laneDiff("lane-2", [changedFile("docs/readme.md")]) },
      "GET /api/repos/repo-1/lanes/lane-2/file": fileRoute("lane-2")
    });

    const { rerender } = render(<DiffView repositoryId="repo-1" laneId="lane-1" path={null} />);
    await screen.findByRole("region", { name: "Changes in src/app.ts" });
    rerender(<DiffView repositoryId="repo-1" laneId="lane-2" path={null} />);

    expect(screen.queryByRole("button", { name: /src\/app\.ts/ })).not.toBeInTheDocument();
    expect(await screen.findByRole("region", { name: "Changes in docs/readme.md" })).toBeInTheDocument();
    expect(screen.getByText("new lane-2 docs/readme.md")).toBeInTheDocument();
    expect(fileRequests(fetcher)).toEqual(["lane-1:src/app.ts", "lane-2:docs/readme.md"]);
  });

  it("rerender_after_error_should_clear_error_for_new_lane", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { status: 404, body: { title: "Not found", detail: "Gone." } },
      "GET /api/repos/repo-1/lanes/lane-2/diff": { body: laneDiff("lane-2", []) }
    });

    const { rerender } = render(<DiffView repositoryId="repo-1" laneId="lane-1" path={null} />);
    await screen.findByText("Gone.");
    rerender(<DiffView repositoryId="repo-1" laneId="lane-2" path={null} />);

    expect(await screen.findByText("No changes yet")).toBeInTheDocument();
    expect(screen.queryByText("Gone.")).not.toBeInTheDocument();
  });

  it("rerender_back_to_loaded_file_should_show_cached_file_while_revalidating", async () => {
    const fetcher = connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", twoFiles) },
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1")
    });

    const { rerender } = render(<DiffView repositoryId="repo-1" laneId="lane-1" path="src/app.ts" />);
    await screen.findByRole("region", { name: "Changes in src/app.ts" });
    rerender(<DiffView repositoryId="repo-1" laneId="lane-1" path="src/new.ts" />);
    await screen.findByRole("region", { name: "Changes in src/new.ts" });
    rerender(<DiffView repositoryId="repo-1" laneId="lane-1" path="src/app.ts" />);

    expect(screen.getByRole("region", { name: "Changes in src/app.ts" })).toBeInTheDocument();
    expect(screen.queryByText("Loading app.ts…")).not.toBeInTheDocument();
    await vi.waitFor(() =>
      expect(fileRequests(fetcher)).toEqual(["lane-1:src/app.ts", "lane-1:src/new.ts", "lane-1:src/app.ts"])
    );
  });

  it("radar_update_for_lane_should_reload_diff_and_open_file", async () => {
    let version = "v1";
    radarStore.set({ "repo-1": snapshot({ lanes: [lane({ id: "lane-1", headCommit: "a".repeat(40) })] }) });
    const fetcher = connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", twoFiles) },
      "GET /api/repos/repo-1/lanes/lane-1/file": (_init, url) => ({
        body: laneFile("lane-1", url.searchParams.get("path") ?? "", { modified: `content ${version}` })
      })
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path="src/app.ts" />);
    expect(await screen.findByText("content v1")).toBeInTheDocument();
    version = "v2";
    act(() => {
      radarStore.set({ "repo-1": snapshot({ lanes: [lane({ id: "lane-1", headCommit: "b".repeat(40) })] }) });
    });

    expect(await screen.findByText("content v2")).toBeInTheDocument();
    const diffRequests = fetcher.mock.calls.filter(([input]) => String(input).endsWith("/diff"));
    expect(diffRequests).toHaveLength(2);
    expect(fileRequests(fetcher)).toEqual(["lane-1:src/app.ts", "lane-1:src/app.ts"]);
  });

  it("radar_update_for_other_lane_should_not_reload", async () => {
    radarStore.set({ "repo-1": snapshot({ lanes: [lane({ id: "lane-1" }), lane({ id: "lane-2" })] }) });
    const fetcher = connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", twoFiles) },
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1")
    });

    render(<DiffView repositoryId="repo-1" laneId="lane-1" path="src/app.ts" />);
    await screen.findByRole("region", { name: "Changes in src/app.ts" });
    act(() => {
      radarStore.set({
        "repo-1": snapshot({ lanes: [lane({ id: "lane-1" }), lane({ id: "lane-2", headCommit: "f".repeat(40) })] })
      });
    });

    expect(fileRequests(fetcher)).toEqual(["lane-1:src/app.ts"]);
  });

  it("refresh_should_keep_the_shown_file_when_another_one_sorts_before_it", async () => {
    let files = [changedFile("src/app.ts")];
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": () => ({ body: laneDiff("lane-1", files) }),
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1")
    });
    const radar = (headCommit: string) => ({ "repo-1": snapshot({ lanes: [lane({ id: "lane-1", headCommit, changedFiles: files })] }) });
    radarStore.set(radar("a".repeat(40)));
    render(<DiffView repositoryId="repo-1" laneId="lane-1" path={null} />);
    expect(await screen.findByRole("region", { name: "Changes in src/app.ts" })).toBeInTheDocument();

    files = [changedFile("README.md"), changedFile("src/app.ts")];
    act(() => radarStore.set(radar("d".repeat(40))));

    expect(await screen.findByRole("button", { name: /^README\.md/ })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /^src\/app\.ts/ })).toHaveAttribute("aria-current", "true");
    expect(screen.getByRole("region", { name: "Changes in src/app.ts" })).toBeInTheDocument();
  });

  it("binary_file_should_not_show_a_line_count", async () => {
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff("lane-1", [{ ...changedFile("logo.png"), additions: 0, deletions: 0 }]) },
      "GET /api/repos/repo-1/lanes/lane-1/file": fileRoute("lane-1", { "logo.png": { body: laneFile("lane-1", "logo.png", { isBinary: true }) } })
    });
    render(<DiffView repositoryId="repo-1" laneId="lane-1" path={null} />);

    expect(await screen.findByText("Binary file")).toBeInTheDocument();
    expect(screen.queryByText("+0")).not.toBeInTheDocument();
  });
});
