import { act, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { useEffect } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { ChangedFile, LaneDiff, LaneFile } from "../../api/types/radar";
import { useRoute } from "../../router/useRoute";
import { runMenuCommand, shortcutCommand } from "../../app/menuCommands";
import { commandKeys, shortcutGroups } from "../../components/keyboard/shortcutKeys";
import { radarStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { changedFile, lane, snapshot } from "../../test/fixtures";
import { DiffView } from "./DiffView";
import { ExpandedDiff } from "./ExpandedDiff";
import { RevisionDiffView } from "./RevisionDiffView";
import { expandedDiffModeKey } from "./expandedDiffMode";
import { clearLaneFileCache } from "./laneFileCache";

vi.mock("./MonacoDiff", () => ({
  default: ({ path }: { path: string }) => <div role="region" aria-label={`Compact changes in ${path}`} />
}));

vi.mock("./ExpandedMonacoDiff", () => ({
  default: function FakeExpandedDiff({
    path,
    sideBySide,
    activeChange,
    onChanges
  }: {
    path: string;
    sideBySide: boolean;
    activeChange: number | null;
    onChanges: (count: number) => void;
  }) {
    useEffect(() => onChanges(3), [path]);
    return <div role="region" aria-label={`Expanded changes in ${path}`} data-side-by-side={String(sideBySide)} data-active-change={String(activeChange)} />;
  }
}));

const files: ChangedFile[] = [changedFile("src/app.ts"), changedFile("src/new.ts", "Added"), changedFile("README.md")];

function laneDiff(changedFiles: ChangedFile[]): LaneDiff {
  return { repositoryId: "repo-1", laneId: "lane-1", baseBranch: "main", mergeBaseCommit: "c".repeat(40), headCommit: "a".repeat(40), changedFiles };
}

function laneFile(path: string): LaneFile {
  return {
    repositoryId: "repo-1",
    laneId: "lane-1",
    path,
    mergeBaseCommit: "c".repeat(40),
    original: path === "src/new.ts" ? null : `old ${path}`,
    modified: `new ${path}`,
    isBinary: false,
    isTooLarge: false
  };
}

function connect() {
  return connectFakeHost({
    "GET /api/repos/repo-1/lanes/lane-1/diff": { body: laneDiff(files) },
    "GET /api/repos/repo-1/lanes/lane-1/history": { body: { repositoryId: "repo-1", laneId: "lane-1", uncommitted: [], commits: [], stashes: [] } },
    "GET /api/repos/repo-1/lanes/lane-1/file": (_init, url) => ({ body: laneFile(url.searchParams.get("path") ?? "") })
  });
}

function requests(fetcher: ReturnType<typeof connect>): string[] {
  return fetcher.mock.calls.map(([input]) => {
    const url = new URL(String(input));
    return `${url.pathname.split("/").at(-1)}${url.searchParams.get("path") ? `:${url.searchParams.get("path")}` : ""}`;
  });
}

function Routed() {
  const route = useRoute();
  return <DiffView repositoryId="repo-1" laneId="lane-1" path={route.name === "lane" ? route.path : null} />;
}

async function openExpanded() {
  const button = await screen.findByRole("button", { name: "Expand diff" });
  button.focus();
  fireEvent.click(button);
  return screen.findByTestId("expanded-diff");
}

describe("ExpandedDiff", () => {
  beforeEach(() => {
    radarStore.set({ "repo-1": snapshot({ lanes: [lane()] }) });
    clearLaneFileCache();
    window.localStorage.removeItem(expandedDiffModeKey);
    window.location.hash = "#/repositories/repo-1/lanes/lane-1?view=diff";
  });

  it("expand_should_open_the_selected_file_without_fetching_again", async () => {
    const fetcher = connect();
    render(<Routed />);
    await screen.findByRole("region", { name: "Compact changes in src/app.ts" });
    const before = requests(fetcher);

    const dialog = await openExpanded();

    expect(await within(dialog).findByRole("region", { name: "Expanded changes in src/app.ts" })).toBeInTheDocument();
    expect(within(dialog).getByText("lf/login against main")).toBeInTheDocument();
    expect(within(dialog).getByTestId("expanded-diff-before")).toHaveTextContent("merge base with main");
    expect(within(dialog).getByTestId("expanded-diff-after")).toHaveTextContent("after (lf/login)");
    expect(requests(fetcher)).toEqual(before);
  });

  it("escape_should_close_and_restore_focus_to_the_expand_button", async () => {
    connect();
    render(<Routed />);
    const dialog = await openExpanded();

    fireEvent.keyDown(dialog, { key: "Escape" });

    await waitFor(() => expect(screen.queryByTestId("expanded-diff")).not.toBeInTheDocument());
    expect(screen.getByRole("button", { name: "Expand diff" })).toHaveFocus();
  });

  it("collapse_button_and_toggle_shortcut_should_close", async () => {
    connect();
    render(<Routed />);
    let dialog = await openExpanded();
    fireEvent.click(within(dialog).getByRole("button", { name: "Collapse diff" }));
    await waitFor(() => expect(screen.queryByTestId("expanded-diff")).not.toBeInTheDocument());

    dialog = await openExpanded();
    fireEvent.keyDown(dialog, { key: "Enter", metaKey: true, shiftKey: true });
    await waitFor(() => expect(screen.queryByTestId("expanded-diff")).not.toBeInTheDocument());
  });

  it("shortcut_should_map_shift_mod_enter_to_the_expand_command_and_list_it_in_the_help", () => {
    expect(shortcutCommand(new KeyboardEvent("keydown", { key: "Enter", code: "Enter", metaKey: true, shiftKey: true }))).toBe("expand-diff");
    expect(shortcutCommand(new KeyboardEvent("keydown", { key: "Enter", code: "Enter", metaKey: true }))).not.toBe("expand-diff");
    expect(commandKeys("expand-diff", "mac")?.keys).toEqual(["⇧", "⌘", "↵"]);
    const lane = shortcutGroups("mac").find((group) => group.titleKey === "shortcuts.group.lane");
    expect(lane?.items.map((item) => item.labelKey)).toContain("command.expandDiff");
    const expanded = shortcutGroups("mac").find((group) => group.titleKey === "shortcuts.group.expandedDiff");
    expect(expanded?.items.map((item) => item.keys.join(""))).toEqual(["J", "K", "N", "P", "Esc"]);
  });

  it("menu_command_should_toggle_the_expanded_view", async () => {
    connect();
    render(<Routed />);
    await screen.findByRole("button", { name: "Expand diff" });

    act(() => runMenuCommand("expand-diff"));

    expect(await screen.findByTestId("expanded-diff")).toBeInTheDocument();
  });

  it("mode_toggle_should_default_to_side_by_side_and_persist", async () => {
    connect();
    const view = render(<Routed />);
    let dialog = await openExpanded();
    const layout = within(dialog).getByRole("radiogroup", { name: "Diff layout" });
    expect(within(layout).getByRole("radio", { name: "Side by side" })).toBeChecked();
    expect(await within(dialog).findByRole("region", { name: /Expanded changes/ })).toHaveAttribute("data-side-by-side", "true");

    fireEvent.click(within(layout).getByRole("radio", { name: "Unified" }));

    expect(within(dialog).getByRole("region", { name: /Expanded changes/ })).toHaveAttribute("data-side-by-side", "false");
    expect(window.localStorage.getItem(expandedDiffModeKey)).toBe("unified");
    view.unmount();

    render(<Routed />);
    dialog = await openExpanded();
    expect(within(dialog).getByRole("radio", { name: "Unified" })).toBeChecked();
  });

  it("j_and_k_should_move_between_files_in_tree_order_and_keep_the_selection_on_close", async () => {
    connect();
    render(<Routed />);
    const dialog = await openExpanded();
    expect(within(dialog).getByTestId("expanded-diff-file-counter")).toHaveTextContent("1 / 3");

    fireEvent.keyDown(dialog, { key: "j" });
    await within(dialog).findByRole("region", { name: "Expanded changes in src/new.ts" });
    expect(within(dialog).getByTestId("expanded-diff-before")).toHaveTextContent("New file, not in main");

    fireEvent.keyDown(dialog, { key: "j" });
    await within(dialog).findByRole("region", { name: "Expanded changes in README.md" });
    expect(within(dialog).getByTestId("expanded-diff-file-counter")).toHaveTextContent("3 / 3");
    expect(within(dialog).getByRole("button", { name: "Next file" })).toBeEnabled();

    fireEvent.keyDown(dialog, { key: "j" });
    await within(dialog).findByRole("region", { name: "Expanded changes in src/app.ts" });
    expect(within(dialog).getByTestId("expanded-diff-file-counter")).toHaveTextContent("1 / 3");

    fireEvent.keyDown(dialog, { key: "k" });
    await within(dialog).findByRole("region", { name: "Expanded changes in README.md" });

    fireEvent.keyDown(dialog, { key: "k" });
    await within(dialog).findByRole("region", { name: "Expanded changes in src/new.ts" });
    expect(within(dialog).queryByTestId("expanded-diff-after")).not.toBeInTheDocument();

    fireEvent.keyDown(dialog, { key: "Escape" });
    await waitFor(() => expect(screen.queryByTestId("expanded-diff")).not.toBeInTheDocument());
    expect(await screen.findByRole("region", { name: "Compact changes in src/new.ts" })).toBeInTheDocument();
  });

  it("n_and_p_should_step_through_changes", async () => {
    connect();
    render(<Routed />);
    const dialog = await openExpanded();
    const counter = within(dialog).getByTestId("expanded-diff-change-counter");
    await waitFor(() => expect(counter).toHaveTextContent("1 / 3"));

    fireEvent.keyDown(dialog, { key: "n" });
    fireEvent.keyDown(dialog, { key: "n" });
    fireEvent.keyDown(dialog, { key: "n" });

    expect(counter).toHaveTextContent("3 / 3");
    expect(within(dialog).getByRole("region", { name: /Expanded changes/ })).toHaveAttribute("data-active-change", "2");
    expect(within(dialog).getByRole("button", { name: "Next change" })).toBeDisabled();

    fireEvent.keyDown(dialog, { key: "p" });
    expect(counter).toHaveTextContent("2 / 3");
  });

  it("shortcuts_should_not_fire_while_typing_in_the_search_field", async () => {
    connect();
    render(<Routed />);
    const dialog = await openExpanded();
    const search = within(dialog).getByRole("textbox", { name: "Search files" });
    search.focus();

    fireEvent.keyDown(search, { key: "k" });
    fireEvent.change(search, { target: { value: "app" } });
    fireEvent.keyDown(search, { key: "Escape" });

    expect(screen.getByTestId("expanded-diff")).toBeInTheDocument();
    expect(within(dialog).getByRole("region", { name: "Expanded changes in src/app.ts" })).toBeInTheDocument();
    expect(search).toHaveValue("");
  });

  it("revision_diff_should_open_the_expanded_view_for_the_commit", async () => {
    const sha = "a1b2c3d".padEnd(40, "0");
    const fetcher = connectFakeHost({
      "GET /api/repos/repo-1/lanes/lane-1/history": {
        body: {
          repositoryId: "repo-1",
          laneId: "lane-1",
          uncommitted: [],
          stashes: [],
          commits: [{ sha, subject: "Fix login", author: "dev", committedAt: "2026-11-23T10:00:00Z", files: [{ path: "src/auth.ts", changeKind: "Modified" }] }]
        }
      },
      [`GET /api/repos/repo-1/lanes/lane-1/commits/${sha}/file`]: (_init, url) => ({
        body: { repositoryId: "repo-1", laneId: "lane-1", path: url.searchParams.get("path"), commit: sha, parentCommit: null, original: "a", modified: "b", isBinary: false, isTooLarge: false }
      })
    });
    render(<RevisionDiffView repositoryId="repo-1" laneId="lane-1" kind="commit" sha={sha} path={null} />);
    await screen.findByRole("region", { name: "Compact changes in src/auth.ts" });
    const count = fetcher.mock.calls.length;

    const dialog = await openExpanded();

    expect(within(dialog).getByRole("heading", { name: "Commit a1b2c3d · Fix login" })).toBeInTheDocument();
    expect(await within(dialog).findByRole("region", { name: "Expanded changes in src/auth.ts" })).toBeInTheDocument();
    expect(within(dialog).getByTestId("expanded-diff-before")).toHaveTextContent("before (parent)");
    expect(within(dialog).getByTestId("expanded-diff-after")).toHaveTextContent("after (a1b2c3d)");
    expect(fetcher.mock.calls).toHaveLength(count);
  });

  it.each([
    { platform: "mac" as const, nativeWindow: true, inset: true },
    { platform: "mac" as const, nativeWindow: false, inset: false },
    { platform: "windows" as const, nativeWindow: true, inset: false }
  ])("header_should_clear_the_window_buttons_only_in_the_native_mac_window %o", ({ platform, nativeWindow, inset }) => {
    render(
      <ExpandedDiff
        open
        onOpenChange={() => undefined}
        title="login"
        subtitle={null}
        before="main"
        after="lf/login"
        files={files}
        selected={null}
        overlapping={new Map()}
        onSelect={() => undefined}
        file={null}
        platform={platform}
        nativeWindow={nativeWindow}
      />
    );

    const header = document.querySelector("[data-slot=expanded-diff-header]");
    expect(header?.classList.contains("pl-[70px]")).toBe(inset);
  });
});
