import { act, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import type { LaneGitStatus } from "../api/types/laneGit";
import type { LaneGitRequest } from "../domain/laneGit/laneGitRequest";
import { laneGitStore } from "../domain/laneGit/laneGitStore";
import { allRepositoryLanes } from "../domain/lanes/laneModel";
import { useRepositoryLanes } from "../domain/lanes/useRepositoryLanes";
import { lanePageCoveredItems, laneMenuGroups } from "../domain/radar/laneMenu";
import { buildLaneRow } from "../domain/radar/laneRows";
import { buildWorkspaceRadar } from "../domain/radar/workspaceRadar";
import { pendingInputsStore } from "../domain/pendingInputs/pendingInputs";
import { task } from "../domain/tasks/taskFixtures";
import { initialTasksState, tasksStore } from "../domain/tasks/taskStore";
import { LaneGitHostContext } from "../features/repositories/lanes/laneGitHost";
import { RadarView } from "../features/repositories/lanes/RadarView";
import { useLaneGitPanel } from "../features/repositories/git/LaneGitPanel";
import { LaneActionsMenu } from "../features/repositories/LaneActionsMenu";
import { RepositoryActionsMenu, repositoryMenuItems } from "../features/repositories/repositoryActions";
import { RepositoriesPage } from "../features/repositories/RepositoriesPage";
import { TaskActionsMenu } from "../features/tasks/TaskMenus";
import { agentsStore, radarStore, repositoriesStore } from "../state/stores";
import { connectFakeHost } from "../test/fakeHost";
import { changedFile, lane, repository as repositoryFixture, session, snapshot } from "../test/fixtures";
import { AppLanePanes } from "./AppLanePanes";
import { runMenuCommand } from "./menuCommands";

const repository = repositoryFixture({ id: "repo-1", name: "api", path: "/code/api", mainLaneId: "main-1" });
const laneId = "ship";

function gitStatus(overrides: Partial<LaneGitStatus> = {}): LaneGitStatus {
  return {
    branch: "lf/ship",
    baseBranch: "main",
    aheadOfBase: 1,
    behindBase: 2,
    upstream: null,
    aheadOfUpstream: 0,
    behindUpstream: 0,
    hasRemote: true,
    uncommittedFiles: [{ path: "src/ship.ts", changeKind: "Modified" }],
    operation: "None",
    conflictedFiles: [],
    conflictMarkersRemain: false,
    agentRunning: false,
    localMergeBlocker: null,
    commitSubjects: [],
    ...overrides
  };
}

function seed(overrides: Parameters<typeof lane>[0] = {}) {
  repositoriesStore.set([repository]);
  agentsStore.set({ "s-ship": session({ id: "s-ship", agentId: "claude-code", laneId, repositoryId: "repo-1", cwd: "/lanes/api/ship", isLive: false }) });
  radarStore.set({
    "repo-1": snapshot({
      repositoryId: "repo-1",
      lanes: [
        lane({
          id: laneId,
          repositoryId: "repo-1",
          name: "ship",
          branch: "lf/ship",
          worktreePath: "/lanes/api/ship",
          aheadBy: 1,
          behindBy: 2,
          hasUncommittedChanges: true,
          changedFiles: [changedFile("src/ship.ts")],
          ...overrides
        })
      ]
    })
  });
  connectFakeHost({
    [`GET /api/repos/repo-1/lanes/${laneId}/git`]: { body: gitStatus() },
    [`GET /api/repos/repo-1/lanes/${laneId}/pull-request`]: { body: { gitHub: "Available", message: null, pullRequest: null } }
  });
}

function expectedListLabels(): string[] {
  const repo = buildWorkspaceRadar([repository], radarStore.get(), Object.values(agentsStore.get()))[0];
  const model = repo.lanes.find((candidate) => candidate.id === laneId);
  if (!model) {
    throw new Error("lane missing");
  }
  const row = buildLaneRow(repo, model, new Map(), new Map(), [], (agentId) => agentId);
  const entry = allRepositoryLanes([repository], radarStore.get(), Object.values(agentsStore.get()), new Set(), new Set())[0]?.lanes.find((candidate) => candidate.id === laneId);
  const noop = () => undefined;
  return laneMenuGroups(row, { repositoryId: "repo-1", repositoryPath: repository.path, baseBranch: "main", entry, canGit: true, requestGit: noop, link: noop, remove: noop })
    .flatMap((group) => group.items)
    .filter((item) => !lanePageCoveredItems.has(item.id))
    .map((item) => item.label);
}

function menuLabels(menu: HTMLElement): string[] {
  return within(menu)
    .getAllByRole("menuitem")
    .map((item) =>
      Array.from(item.childNodes)
        .filter((node) => node.nodeType === Node.TEXT_NODE)
        .map((node) => node.textContent)
        .join("")
        .trim()
    );
}

function RecordingGitHost(_: { request: LaneGitRequest }) {
  return null;
}

function LanePage() {
  const entry = useRepositoryLanes().groups[0]?.lanes.find((candidate) => candidate.id === laneId);
  return entry ? <LanePageMenu entry={entry} /> : null;
}

function LanePageMenu({ entry }: { entry: NonNullable<ReturnType<typeof useRepositoryLanes>["groups"][number]["lanes"][number]> }) {
  const git = useLaneGitPanel({ lane: entry, radarLaneId: laneId, revision: "r1" });
  return (
    <AppLanePanes>
      <TooltipProvider>
        {git.actions}
        <LaneActionsMenu lane={entry} repository={repository} git={git} />
        {git.dialogs}
      </TooltipProvider>
    </AppLanePanes>
  );
}

async function openListMenu(): Promise<string[]> {
  const view = render(
    <LaneGitHostContext.Provider value={RecordingGitHost}>
      <RadarView repositoryId="repo-1" />
    </LaneGitHostContext.Provider>
  );
  fireEvent.contextMenu(within(screen.getByRole("table", { name: "Lanes" })).getByRole("row", { name: /^ship,/ }));
  const labels = menuLabels(await screen.findByRole("menu"));
  view.unmount();
  return labels;
}

async function openPageMenu(): Promise<HTMLElement> {
  render(<LanePage />);
  await screen.findByRole("button", { name: "Commit" });
  await userEvent.click(screen.getByRole("button", { name: "More lane actions" }));
  return screen.findByRole("menu");
}

describe("detail menus offer the list menu actions", () => {
  beforeEach(() => {
    laneGitStore.set({});
    tasksStore.set({ ...initialTasksState, loaded: true });
  });

  afterEach(() => {
    repositoriesStore.set([]);
    radarStore.set({});
    agentsStore.set({});
    pendingInputsStore.set([]);
    tasksStore.set(initialTasksState);
    laneGitStore.set({});
    window.location.hash = "";
  });

  it("lane_page_menu_should_list_every_radar_row_action_in_the_same_order", async () => {
    seed();
    const listed = await openListMenu();
    const expected = expectedListLabels();
    expect(listed.filter((label) => !["Open chat", "Open diff"].includes(label))).toEqual(expected);
    expect(expected.filter((label) => label === "Update from main")).toHaveLength(1);
    expect(expected).toEqual(expect.arrayContaining(["Commit…", "Push", "Merge or create pull request…", "Link task…", "Archive lane", "Delete lane…"]));

    const page = menuLabels(await openPageMenu());
    expect(page.filter((label) => label !== "Discard changes…")).toEqual(expected);
    expect(page).toContain("Discard changes…");
  });

  it("lane_page_menu_should_open_without_git_status_and_from_its_shortcut", async () => {
    seed();
    connectFakeHost({});
    render(<LanePage />);

    act(() => runMenuCommand("lane-actions"));
    const menu = await screen.findByRole("menu");
    expect(within(menu).getByRole("menuitem", { name: /Open in editor/ })).toBeInTheDocument();
    expect(within(menu).getByRole("menuitem", { name: /Link task/ })).toBeInTheDocument();
  });

  it("lane_page_menu_should_close_before_the_delete_dialog_opens", async () => {
    seed();
    connectFakeHost({
      [`GET /api/repos/repo-1/lanes/${laneId}/git`]: { body: gitStatus() },
      [`GET /api/repos/repo-1/lanes/${laneId}/pull-request`]: { body: { gitHub: "Available", message: null, pullRequest: null } },
      [`GET /api/repos/repo-1/lanes/${laneId}/deletion`]: { body: { laneId, worktreePath: null, branch: null, canRemoveWorktree: false, pending: null, runs: [] } }
    });
    const menu = await openPageMenu();
    expect(within(menu).getByRole("menuitem", { name: "Archive lane" })).toBeEnabled();
    await userEvent.click(within(menu).getByRole("menuitem", { name: "Delete lane…" }));

    expect(await screen.findByRole("alertdialog", { name: "Delete ship?" })).toBeInTheDocument();
    expect(screen.queryByRole("menu")).not.toBeInTheDocument();
  });

  it("lane_page_menu_should_say_why_archive_is_disabled_while_the_session_is_live", async () => {
    seed();
    agentsStore.set({ "s-ship": session({ id: "s-ship", laneId, repositoryId: "repo-1", kind: "Managed", status: "Idle", isLive: true }) });
    const menu = await openPageMenu();

    const archive = within(menu).getByRole("menuitem", { name: /Archive lane/ });
    expect(archive).toHaveAttribute("aria-disabled", "true");
    expect(archive).toHaveTextContent("End the session first.");
  });

  it("lane_page_menu_should_run_git_actions_through_the_page_panel", async () => {
    seed();
    const menu = await openPageMenu();
    await userEvent.click(within(menu).getByRole("menuitem", { name: /^Commit…/ }));

    expect(await screen.findByRole("dialog", { name: "Commit" })).toBeInTheDocument();
  });

  it("lane_page_menu_should_hide_push_and_the_ship_options_without_a_remote_and_show_an_icon_on_every_item", async () => {
    seed();
    connectFakeHost({
      [`GET /api/repos/repo-1/lanes/${laneId}/git`]: { body: gitStatus({ hasRemote: false }) },
      [`GET /api/repos/repo-1/lanes/${laneId}/pull-request`]: { body: { gitHub: "NoGitHubRemote", message: null, pullRequest: null } }
    });
    const menu = await openPageMenu();

    expect(within(menu).queryByRole("menuitem", { name: "Push" })).not.toBeInTheDocument();
    expect(within(menu).getByRole("menuitem", { name: /^Merge locally…/ })).toBeInTheDocument();
    expect(within(menu).queryByRole("menuitem", { name: /pull request/ })).not.toBeInTheDocument();
    for (const item of within(menu).getAllByRole("menuitem")) {
      expect(item.querySelector("svg")).not.toBeNull();
    }
    expect(screen.queryByRole("button", { name: "More merge options", hidden: true })).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Merge locally", hidden: true })).toBeInTheDocument();
  });

  it("lane_page_menu_should_say_change_linked_tasks_once_a_task_is_linked", async () => {
    seed();
    tasksStore.set({ ...initialTasksState, loaded: true, byId: { one: task({ id: "one", repositoryId: "repo-1", laneIds: [laneId] }) } });
    const menu = await openPageMenu();

    expect(within(menu).getByRole("menuitem", { name: "Change linked tasks…" })).toBeInTheDocument();
  });

  it("lane_page_menu_should_return_focus_to_its_trigger_when_the_dialog_it_opened_closes", async () => {
    seed();
    const menu = await openPageMenu();
    await userEvent.click(within(menu).getByRole("menuitem", { name: /^Commit…/ }));
    await screen.findByRole("dialog", { name: "Commit" });
    await userEvent.keyboard("{Escape}");

    await waitFor(() => expect(screen.queryByRole("dialog", { name: "Commit" })).not.toBeInTheDocument());
    expect(screen.getByRole("button", { name: "More lane actions" })).toHaveFocus();
  });

  it("repository_page_menu_should_list_the_repository_tree_actions", async () => {
    seed();
    render(
      <AppLanePanes>
        <TooltipProvider>
          <RepositoriesPage route={{ name: "repositories", repositoryId: null }} />
        </TooltipProvider>
      </AppLanePanes>
    );
    fireEvent.contextMenu(within(screen.getByRole("navigation")).getByRole("button", { name: /^api/ }));
    const tree = menuLabels(await screen.findByRole("menu"));
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(screen.queryByRole("menu")).not.toBeInTheDocument());

    function RepositoryPageMenu() {
      const group = useRepositoryLanes().groups[0];
      return group ? <RepositoryActionsMenu group={group} /> : null;
    }
    render(
      <TooltipProvider>
        <RepositoryPageMenu />
      </TooltipProvider>
    );
    await userEvent.click(screen.getByRole("button", { name: "More actions for api" }));
    const page = menuLabels(await screen.findByRole("menu"));

    const noop = () => undefined;
    const group = { repository, lanes: [], loading: false } as unknown as Parameters<typeof repositoryMenuItems>[0];
    expect(repositoryMenuItems(group, { archiveAll: noop, deleteAll: noop, remove: noop }).map((item) => item.label)).toEqual(
      expect.arrayContaining(["New lane…", "Import sessions…", "Remove repository…"])
    );
    expect(page).toEqual(tree);
  });

  it("task_detail_menu_should_list_every_task_list_action_except_open", async () => {
    const item = task({ id: "task-1", repositoryId: "repo-1", key: "LF-1" });
    const noop = () => undefined;
    const list = render(
      <TaskActionsMenu task={item} onOpen={noop} onStartLane={noop} trigger={<button type="button">list</button>} />
    );
    await userEvent.click(screen.getByRole("button", { name: "list" }));
    const listed = menuLabels(await screen.findByRole("menu"));
    list.unmount();

    render(<TaskActionsMenu task={item} onStartLane={noop} trigger={<button type="button">detail</button>} />);
    await userEvent.click(screen.getByRole("button", { name: "detail" }));
    const detail = menuLabels(await screen.findByRole("menu"));

    expect(detail).toEqual(listed.filter((label) => label !== "Open"));
    expect(detail).toEqual(expect.arrayContaining(["Start lane…", "Status", "Priority"]));
  });
});
