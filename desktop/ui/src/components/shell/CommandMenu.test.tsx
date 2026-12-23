import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { agentsStore, radarStore, repositoriesStore, uiStore } from "../../state/stores";
import { lane, session, snapshot } from "../../test/fixtures";
import { CommandMenu, launcherScore } from "./CommandMenu";
import { limitsPanelStore } from "../../state/limitsPanel";
import { shortcutsDialogStore } from "../../state/shortcutsDialog";
import { initialTasksState, tasksStore } from "../../domain/tasks/taskStore";
import { task } from "../../domain/tasks/taskFixtures";
import { newTaskStore } from "../../domain/tasks/newTask";

describe("CommandMenu", () => {
  beforeEach(() => {
    vi.stubGlobal("ResizeObserver", class {
      observe() {}
      unobserve() {}
      disconnect() {}
    });
    Element.prototype.scrollIntoView = vi.fn();
    window.location.hash = "#/home";
    window.localStorage.clear();
    repositoriesStore.set([{ id: "repo-1", name: "api", path: "/code/api", baseBranch: "main", mainLaneId: "main-repo-1", registeredAt: "" }]);
    agentsStore.set({ "agent-1": session({ id: "agent-1", title: "Refactor login", cwd: "/lanes/api/login", laneId: "lane-login" }) });
    radarStore.set({ "repo-1": snapshot({ lanes: [lane({ id: "lane-login", name: "login", worktreePath: "/lanes/api/login" })] }) });
    uiStore.set({ importSessions: null, scanFolder: null, initializeGit: null, newLane: null, commandMenuOpen: true, sidebarHidden: false });
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    repositoriesStore.set([]);
    agentsStore.set({});
    radarStore.set({});
    uiStore.set({ importSessions: null, scanFolder: null, initializeGit: null, newLane: null, commandMenuOpen: false, sidebarHidden: false });
    shortcutsDialogStore.set(false);
    tasksStore.set(initialTasksState);
    newTaskStore.set(null);
  });

  it("shows_create_and_go_to_commands_without_repositories_or_lanes_until_searching", () => {
    render(<CommandMenu />);

    expect(screen.getByRole("group", { name: "Create" })).toBeInTheDocument();
    expect(screen.getByRole("option", { name: /^Home\s*G\s*then\s*H/ })).toBeInTheDocument();
    expect(screen.getByRole("option", { name: /^Show limits\s*G\s*then\s*U/ })).toBeInTheDocument();
    expect(screen.queryByRole("option", { name: /^Usage/ })).not.toBeInTheDocument();
    expect(screen.queryByRole("option", { name: "api" })).not.toBeInTheDocument();
    expect(screen.queryByRole("option", { name: /^login/ })).not.toBeInTheDocument();
  });

  it("finds_repositories_when_searching_for_radar", async () => {
    render(<CommandMenu />);

    await userEvent.type(screen.getByPlaceholderText("Type a command or search lanes and tasks"), "radar");

    expect(screen.getByRole("option", { name: /^Repositories/ })).toBeInTheDocument();
    expect(screen.getByRole("option", { name: "api" })).toBeInTheDocument();
    expect(screen.queryByRole("option", { name: /Refactor login/ })).not.toBeInTheDocument();
  });

  it("ranks_an_exact_title_match_first", async () => {
    render(<CommandMenu />);

    await userEvent.type(screen.getByPlaceholderText("Type a command or search lanes and tasks"), "Repositories");

    expect(screen.getAllByRole("option")[0]).toHaveTextContent(/^Repositories/);
    expect(screen.getAllByRole("option")[0]).toHaveAttribute("aria-selected", "true");
  });

  it("scores_exact_then_prefix_then_title_words_then_other_matches", () => {
    expect(launcherScore("Repositories", "Repositories repository radar", "repositories")).toBe(1);
    expect(launcherScore("Repositories", "Repositories repository radar", "repo")).toBe(0.8);
    expect(launcherScore("Open settings", "Open settings", "settings")).toBe(0.6);
    expect(launcherScore("api", "api repository radar", "radar")).toBe(0.3);
    expect(launcherScore("api", "api repository", "radar")).toBe(0);
  });

  it("leaves_control_k_and_control_n_to_the_app_shortcuts_like_on_windows", async () => {
    render(<CommandMenu />);
    const seen: string[] = [];
    const record = (event: KeyboardEvent) => {
      if (event.ctrlKey && event.key !== "Control") {
        seen.push(`${event.key}:${event.defaultPrevented}`);
      }
    };
    window.addEventListener("keydown", record);

    await userEvent.click(screen.getByPlaceholderText("Type a command or search lanes and tasks"));
    await userEvent.keyboard("{Control>}k{/Control}{Control>}n{/Control}");
    window.removeEventListener("keydown", record);

    expect(seen).toEqual(["k:false", "n:false"]);
  });

  it("opens_a_repository_and_a_lane", async () => {
    render(<CommandMenu />);

    await userEvent.type(screen.getByPlaceholderText("Type a command or search lanes and tasks"), "api");
    await userEvent.click(screen.getByRole("option", { name: "api" }));
    expect(window.location.hash).toBe("#/repositories/repo-1");

    uiStore.set((current) => ({ ...current, commandMenuOpen: true }));
    await userEvent.type(await screen.findByPlaceholderText("Type a command or search lanes and tasks"), "lf/login");
    await userEvent.click(await screen.findByRole("option", { name: /^login/ }));
    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-login");
  });

  it("lists_lanes_on_the_lanes_page_and_goes_back_with_backspace", async () => {
    render(<CommandMenu />);

    await userEvent.click(screen.getByRole("option", { name: /Search lanes/ }));
    const input = screen.getByPlaceholderText("Search lanes by name, branch, or repository");
    expect(screen.getByRole("option", { name: /^login\s*api · Idle/ })).toBeInTheDocument();
    expect(screen.queryByRole("group", { name: "Create" })).not.toBeInTheDocument();

    await userEvent.type(input, "{Backspace}");
    expect(screen.getByPlaceholderText("Type a command or search lanes and tasks")).toBeInTheDocument();
  });

  it("clears_the_query_on_escape_before_closing", async () => {
    render(<CommandMenu />);
    const input = screen.getByPlaceholderText("Type a command or search lanes and tasks");

    await userEvent.type(input, "usage");
    await userEvent.keyboard("{Escape}");
    expect(input).toHaveValue("");
    expect(uiStore.get().commandMenuOpen).toBe(true);

    await userEvent.keyboard("{Escape}");
    expect(uiStore.get().commandMenuOpen).toBe(false);
  });

  it("opens_the_limits_panel_and_remembers_it_as_recent", async () => {
    window.location.hash = "#/tasks";
    render(<CommandMenu />);

    await userEvent.click(screen.getByRole("option", { name: /^Show limits/ }));
    expect(limitsPanelStore.get()).toBe(true);
    expect(window.location.hash).toBe("#/tasks");

    uiStore.set((current) => ({ ...current, commandMenuOpen: true }));
    const recent = await screen.findByRole("group", { name: "Recent" });
    expect(within(recent).getByRole("option", { name: /^Show limits/ })).toBeInTheDocument();
    limitsPanelStore.set(false);
  });

  it("offers_the_overlap_sidebar_toggle_only_on_overlap_pages", async () => {
    const { unmount } = render(<CommandMenu />);
    expect(screen.getByRole("option", { name: /^Collapse or expand the page sidebar/ })).toBeInTheDocument();
    expect(screen.queryByRole("option", { name: /^Collapse or expand the overlap sidebar/ })).not.toBeInTheDocument();
    unmount();

    window.location.hash = "#/repositories/repo-1/overlap?overlap=files";
    render(<CommandMenu />);
    const onMenu = vi.fn();
    window.addEventListener("laneforge:menu", onMenu);

    await userEvent.click(screen.getByRole("option", { name: /^Collapse or expand the overlap sidebar/ }));

    window.removeEventListener("laneforge:menu", onMenu);
    expect(uiStore.get().commandMenuOpen).toBe(false);
    expect(onMenu).toHaveBeenCalledWith(expect.objectContaining({ detail: "toggle-overlap-nav" }));
  });

  it("opens_the_shortcuts_dialog_from_the_footer", async () => {
    render(<CommandMenu />);

    await userEvent.click(screen.getByRole("button", { name: /All shortcuts/ }));

    expect(uiStore.get().commandMenuOpen).toBe(false);
    expect(shortcutsDialogStore.get()).toBe(true);
  });
  it("finds_a_task_by_key_or_title_and_opens_it", async () => {
    tasksStore.set({ ...initialTasksState, loaded: true, byId: { "task-1": task({ id: "task-1", key: "WEB-1", title: "Add retry to checkout API" }) } });
    render(<CommandMenu />);
    const input = screen.getByPlaceholderText("Type a command or search lanes and tasks");

    await userEvent.type(input, "WEB-1");
    expect(within(screen.getByRole("group", { name: "Tasks" })).getByRole("option", { name: /^WEB-1 Add retry to checkout API/ })).toBeInTheDocument();
    await userEvent.clear(input);
    await userEvent.type(input, "retry");
    await userEvent.click(screen.getByRole("option", { name: /^WEB-1 Add retry/ }));

    expect(window.location.hash).toBe("#/tasks/task-1");
  });

  it("offers_lane_commands_while_a_lane_is_open", async () => {
    window.location.hash = "#/repositories/repo-1/lanes/lane-login";
    agentsStore.set({ "agent-1": session({ id: "agent-1", title: "Refactor login", cwd: "/lanes/api/login", laneId: "lane-login", isLive: true }) });
    radarStore.set({ "repo-1": snapshot({ lanes: [lane({ id: "lane-login", name: "login", branch: "lf/login", worktreePath: "/lanes/api/login" })] }) });
    render(<CommandMenu />);

    const group = screen.getByRole("group", { name: "Lane" });
    expect(within(group).getAllByRole("option").map((option) => option.textContent?.replace(/[⇧⌘⌃]|Ctrl|Shift|\+|[A-Z]$/g, "").trim())).toEqual([
      "Commit lane changes",
      "Merge or create pull request",
      "End session",
      "Open lane in editor",
      "Copy branch name"
    ]);
    const onMenu = vi.fn();
    window.addEventListener("laneforge:menu", onMenu);
    await userEvent.click(within(group).getByRole("option", { name: /^Commit lane changes/ }));
    window.removeEventListener("laneforge:menu", onMenu);
    expect(onMenu).toHaveBeenCalledWith(expect.objectContaining({ detail: "commit-lane" }));

    uiStore.set((current) => ({ ...current, commandMenuOpen: true }));
    await userEvent.click(await screen.findByRole("option", { name: /^End session/ }));
    expect(await screen.findByRole("alertdialog", { name: "End this session?" })).toBeInTheDocument();
  });

  it("opens_a_new_task_from_create", async () => {
    render(<CommandMenu />);

    await userEvent.click(within(screen.getByRole("group", { name: "Create" })).getByRole("option", { name: /^New task/ }));

    expect(newTaskStore.get()).toMatchObject({ repositoryId: null, status: "backlog" });
  });

  it("lists_a_recent_command_once_and_keeps_view_commands_apart_from_go_to", async () => {
    window.localStorage.setItem("laneforge-launcher-recent", JSON.stringify(["import-sessions"]));
    window.location.hash = "#/repositories/repo-1/lanes/lane-login?view=diff";
    render(<CommandMenu />);

    expect(screen.getAllByRole("option", { name: /^Import sessions/ })).toHaveLength(1);
    expect(within(screen.getByRole("group", { name: "Go to" })).getByRole("option", { name: /^Show limits/ })).toBeInTheDocument();
    expect(within(screen.getByRole("group", { name: "View" })).getByRole("option", { name: /^Expand or collapse the diff/ })).toBeInTheDocument();
    expect(screen.queryByRole("group", { name: "Settings" })).not.toBeInTheDocument();
  });

  it("marks_a_lane_that_conflicts_with_main_like_the_tree", async () => {
    radarStore.set({ "repo-1": snapshot({ lanes: [lane({ id: "lane-login", name: "login", worktreePath: "/lanes/api/login", baseConflictFiles: ["src/a.ts"] })] }) });
    render(<CommandMenu />);

    await userEvent.type(screen.getByPlaceholderText("Type a command or search lanes and tasks"), "login");

    const option = screen.getByRole("option", { name: /^login\s*api · Conflicts with main · 1 file/ });
    expect(option.querySelector("[data-lane-conflict]")).toBeInTheDocument();
  });

  it("says_what_escape_does_and_returns_focus_to_where_it_was", async () => {
    uiStore.set((current) => ({ ...current, commandMenuOpen: false }));
    render(
      <>
        <button type="button">Before</button>
        <CommandMenu />
      </>
    );
    screen.getByRole("button", { name: "Before" }).focus();
    uiStore.set((current) => ({ ...current, commandMenuOpen: true }));
    const input = await screen.findByPlaceholderText("Type a command or search lanes and tasks");
    const footer = () => screen.getByText("Esc").parentElement;
    expect(footer()).toHaveTextContent(/close$/);

    await userEvent.type(input, "usage");
    expect(footer()).toHaveTextContent(/clear$/);
    await userEvent.keyboard("{Escape}{Escape}");

    expect(uiStore.get().commandMenuOpen).toBe(false);
    await vi.waitFor(() => expect(screen.getByRole("button", { name: "Before" })).toHaveFocus());
  });

  it("puts_the_task_with_the_exact_key_first", async () => {
    const keys = ["MEGA-329", "MEGA-320", "MEGA-32", "MEGA-3"];
    tasksStore.set({ ...initialTasksState, loaded: true, byId: Object.fromEntries(keys.map((key) => [key, task({ id: key, key, title: "Same title" })])) });
    render(<CommandMenu />);
    const input = screen.getByPlaceholderText("Type a command or search lanes and tasks");

    for (const key of ["mega-32", "MEGA-3"]) {
      await userEvent.clear(input);
      await userEvent.type(input, key);
      const first = screen.getAllByRole("option")[0];
      expect(first).toHaveTextContent(`${key.toUpperCase()} Same title`);
      expect(first).toHaveAttribute("aria-selected", "true");
    }
  });
});
