import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { radarStore, repositoriesStore, settingsStore, uiStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { lane, settings, snapshot } from "../../test/fixtures";
import { task } from "../../domain/tasks/taskFixtures";
import { initialTasksState, tasksStore } from "../../domain/tasks/taskStore";
import { NewLaneDialog } from "./NewLaneDialog";

const toast = vi.hoisted(() => ({ success: vi.fn(), error: vi.fn(), warning: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

const repository = { id: "repo-1", name: "chatly", path: "/repo", baseBranch: "main", mainLaneId: "main-repo-1", registeredAt: "", taskPrefix: "API" };

const loginTask = task({ id: "task-login", number: 12, key: "API-12", title: "Fix OAuth login", status: "todo" });
const otherTask = task({ id: "task-docs", number: 13, key: "API-13", title: "Write docs", status: "backlog" });

function seedTasks() {
  tasksStore.set({ ...initialTasksState, loaded: true, byId: { [loginTask.id]: loginTask, [otherTask.id]: otherTask } });
}

async function chooseTask(title: string) {
  await userEvent.click(screen.getByRole("button", { name: "Add task" }));
  await userEvent.click(await screen.findByRole("option", { name: new RegExp(title) }));
  await userEvent.keyboard("{Escape}");
}

function taskChips(): string[] {
  return screen.queryAllByTestId("task-chip").map((chip) => chip.textContent ?? "");
}

function nameInput(): HTMLElement {
  return screen.getByLabelText("Name");
}

function derivedBranch(): HTMLElement {
  return screen.getByTestId("new-lane-derived-branch");
}

function postedBody(fetcher: ReturnType<typeof connectFakeHost>, path: string): unknown {
  const request = fetcher.mock.calls.find(([url, init]) => new URL(String(url)).pathname === path && init?.method === "POST");
  return request ? JSON.parse(String(request[1]?.body)) : undefined;
}

describe("NewLaneDialog", () => {
  beforeEach(() => {
    window.localStorage.clear();
    repositoriesStore.set([repository]);
    radarStore.set({});
    settingsStore.set(settings({ defaultMode: "plan" }));
    uiStore.set({ importSessions: null, scanFolder: null, initializeGit: null, newLane: { repositoryId: "repo-1" }, commandMenuOpen: false, sidebarHidden: false });
    window.location.hash = "";
    tasksStore.set(initialTasksState);
    toast.success.mockClear();
    toast.error.mockClear();
    toast.warning.mockClear();
  });

  it("create_lane_should_show_errors_and_not_call_host_when_name_is_empty", async () => {
    const fetcher = connectFakeHost({});
    render(<NewLaneDialog />);

    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    expect(screen.getByText("Enter a lane name.")).toBeInTheDocument();
    expect(fetcher.mock.calls.some(([, init]) => init?.method === "POST")).toBe(false);
  });

  it("lane_name_should_disable_browser_text_correction", () => {
    connectFakeHost({});
    render(<NewLaneDialog />);

    const name = nameInput();
    expect(name).toHaveAttribute("autocapitalize", "none");
    expect(name).toHaveAttribute("autocorrect", "off");
    expect(name).toHaveAttribute("spellcheck", "false");
  });

  it("open_should_ask_for_a_repository_when_none_is_selected", async () => {
    repositoriesStore.set([repository, { ...repository, id: "repo-2", name: "other" }]);
    uiStore.set({ importSessions: null, scanFolder: null, initializeGit: null, newLane: { repositoryId: null }, commandMenuOpen: false, sidebarHidden: false });
    const fetcher = connectFakeHost({});
    render(<NewLaneDialog />);
    await userEvent.type(nameInput(), "lane");

    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    expect(screen.getByRole("combobox", { name: "Repository" })).toHaveAttribute("aria-invalid", "true");
    expect(screen.getByText("Choose a repository.")).toBeInTheDocument();
    expect(screen.getByRole("combobox", { name: "Repository" })).toHaveFocus();
    expect(fetcher.mock.calls.some(([, init]) => init?.method === "POST")).toBe(false);
  });

  it("open_should_preselect_the_repository_used_last_when_the_page_has_none", async () => {
    window.localStorage.clear();
    repositoriesStore.set([repository, { ...repository, id: "repo-2", name: "other" }]);
    uiStore.set({ importSessions: null, scanFolder: null, initializeGit: null, newLane: { repositoryId: null }, commandMenuOpen: false, sidebarHidden: false });
    connectFakeHost({ "POST /api/repos/repo-2/lanes": { body: { id: "lane-9", name: "lane" } } });
    const view = render(<NewLaneDialog />);
    await userEvent.click(screen.getByRole("combobox", { name: "Repository" }));
    await userEvent.click(await screen.findByRole("option", { name: "other" }));
    await userEvent.type(nameInput(), "lane");
    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));
    view.unmount();

    uiStore.set({ importSessions: null, scanFolder: null, initializeGit: null, newLane: { repositoryId: null }, commandMenuOpen: false, sidebarHidden: false });
    render(<NewLaneDialog />);

    expect(screen.getByRole("combobox", { name: "Repository" })).toHaveTextContent("other");
    window.localStorage.clear();
  });

  it("open_should_prefer_the_page_repository_over_the_last_used_one", () => {
    window.localStorage.setItem("laneforge.newLane.lastRepository", "repo-2");
    repositoriesStore.set([repository, { ...repository, id: "repo-2", name: "other" }]);
    uiStore.set({ importSessions: null, scanFolder: null, initializeGit: null, newLane: { repositoryId: repository.id }, commandMenuOpen: false, sidebarHidden: false });
    render(<NewLaneDialog />);

    expect(screen.getByRole("combobox", { name: "Repository" })).toHaveTextContent(repository.name);
    window.localStorage.clear();
  });

  it("lane_name_should_accept_free_text_and_reject_the_reserved_main_name", async () => {
    connectFakeHost({});
    render(<NewLaneDialog />);

    await userEvent.type(nameInput(), "Auth: session refactor");
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
    expect(derivedBranch()).toHaveTextContent("lf/auth-session-refactor");

    await userEvent.clear(nameInput());
    await userEvent.type(nameInput(), "Main");
    expect(screen.getByRole("alert")).toHaveTextContent("Use up to 80 characters on one line.");
  });

  it("derived_branch_should_follow_the_name_while_typing", async () => {
    connectFakeHost({});
    render(<NewLaneDialog />);

    await userEvent.type(nameInput(), "Größe");
    expect(derivedBranch()).toHaveTextContent("lf/grosse");
    await userEvent.type(nameInput(), " fix");
    expect(derivedBranch()).toHaveTextContent("lf/grosse-fix");
  });

  it("custom_branch_should_be_sent_with_the_name", async () => {
    const fetcher = connectFakeHost({
      "POST /api/repos/repo-1/lanes": { status: 201, body: lane({ id: "lane-login", name: "Login flow", branch: "feature/login" }) },
      "GET /api/repos/repo-1/radar": { body: snapshot({ lanes: [lane({ id: "lane-login", name: "Login flow", branch: "feature/login" })] }) }
    });
    render(<NewLaneDialog />);
    await userEvent.type(nameInput(), "Login flow");

    await userEvent.click(screen.getByRole("button", { name: "Edit branch" }));
    const branch = screen.getByLabelText("Branch");
    expect(branch).toHaveValue("lf/login-flow");
    await waitFor(() => expect(branch).toHaveFocus());
    await userEvent.clear(branch);
    await userEvent.type(branch, "feature/login");
    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    await waitFor(() => expect(postedBody(fetcher, "/api/repos/repo-1/lanes")).toEqual({ name: "Login flow", branch: "feature/login" }));
  });

  it("custom_branch_should_validate_inline_and_reset_to_the_derived_branch", async () => {
    radarStore.set({ "repo-1": snapshot({ lanes: [lane({ id: "lane-login", name: "Login", branch: "lf/login" })] }) });
    const fetcher = connectFakeHost({});
    render(<NewLaneDialog />);
    await userEvent.type(nameInput(), "Login");
    expect(derivedBranch()).toHaveTextContent("lf/login-2");

    await userEvent.click(screen.getByRole("button", { name: "Edit branch" }));
    const branch = screen.getByLabelText("Branch");
    await userEvent.clear(branch);
    await userEvent.type(branch, "bad branch");
    expect(screen.getByRole("alert")).toHaveTextContent("Use a valid Git branch name");
    await userEvent.clear(branch);
    expect(screen.getByRole("alert")).toHaveTextContent("Enter a branch name.");
    await userEvent.type(branch, "lf/login");
    expect(screen.getByRole("alert")).toHaveTextContent("A branch with this name already exists.");
    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));
    expect(fetcher.mock.calls.some(([, init]) => init?.method === "POST")).toBe(false);

    await userEvent.click(screen.getByRole("button", { name: "Reset to lf/login-2" }));
    expect(screen.queryByLabelText("Branch")).not.toBeInTheDocument();
    expect(derivedBranch()).toHaveTextContent("lf/login-2");
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
  });

  it("create_lane_should_show_host_conflict_inline", async () => {
    connectFakeHost({
      "POST /api/repos/repo-1/lanes": { status: 409, body: { title: "Lane already exists", detail: "x", errorCode: "Lane.AlreadyExists" } }
    });
    render(<NewLaneDialog />);
    await userEvent.type(nameInput(), "taken");

    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    expect(await screen.findByText("A branch with this name already exists.")).toBeInTheDocument();
    expect(uiStore.get().newLane).not.toBeNull();
  });

  it("create_lane_should_create_without_agent_close_and_open_the_lane", async () => {
    const fetcher = connectFakeHost({
      "POST /api/repos/repo-1/lanes": { status: 201, body: lane({ id: "lane-empty", name: "empty", branch: "lf/empty" }) },
      "GET /api/repos/repo-1/radar": { body: snapshot({ lanes: [lane({ id: "lane-empty", name: "empty", branch: "lf/empty" })] }) }
    });
    render(<NewLaneDialog />);
    await userEvent.type(nameInput(), "empty");

    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    await waitFor(() => expect(uiStore.get().newLane).toBeNull());
    expect(postedBody(fetcher, "/api/repos/repo-1/lanes")).toEqual({ name: "empty" });
    expect(postedBody(fetcher, "/api/agents")).toBeUndefined();
    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-empty");
  });

  it("create_lane_should_know_the_new_lane_even_when_the_lane_list_is_still_old", async () => {
    connectFakeHost({
      "POST /api/repos/repo-1/lanes": { status: 201, body: lane({ id: "lane-empty", name: "empty", branch: "lf/empty" }) },
      "GET /api/repos/repo-1/radar": { body: snapshot({ lanes: [] }) }
    });
    render(<NewLaneDialog />);
    await userEvent.type(nameInput(), "empty");

    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    await waitFor(() => expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-empty"));
    expect(radarStore.get()["repo-1"].lanes.map((known) => known.id)).toEqual(["lane-empty"]);
  });

  it("open_should_offer_repository_branches_and_send_the_chosen_base", async () => {
    const fetcher = connectFakeHost({
      "GET /api/repos/repo-1/branches": {
        body: {
          repositoryId: "repo-1",
          baseBranch: "main",
          branches: [
            { name: "main", headCommit: "a", isBase: true, isLane: false },
            { name: "release/1.0", headCommit: "b", isBase: false, isLane: false },
            { name: "old", headCommit: "c", isBase: false, isLane: true }
          ]
        }
      },
      "POST /api/repos/repo-1/lanes": { status: 201, body: lane({ id: "branch:lf/release-fix" }) },
      "GET /api/repos/repo-1/radar": { body: snapshot() }
    });
    render(<NewLaneDialog />);

    await userEvent.click(screen.getByRole("button", { name: "Base branch: main" }));
    await screen.findByRole("option", { name: "release/1.0" });
    expect(screen.queryByRole("option", { name: "old" })).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole("option", { name: "release/1.0" }));
    await userEvent.type(nameInput(), "release-fix");
    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    await waitFor(() => expect(postedBody(fetcher, "/api/repos/repo-1/lanes")).toEqual({ name: "release-fix", baseBranch: "release/1.0" }));
  });

  it("create_lane_should_show_unknown_base_branch_inline", async () => {
    connectFakeHost({
      "POST /api/repos/repo-1/lanes": {
        status: 400,
        body: { title: "Base branch not found", detail: "Base branch 'gone' was not found.", errorCode: "Repository.BaseBranchNotFound" }
      }
    });
    render(<NewLaneDialog />);
    await userEvent.type(nameInput(), "lane");

    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    expect(await screen.findByText("Base branch 'gone' was not found.")).toBeInTheDocument();
  });

  it("a_taken_lane_name_should_show_a_warning", async () => {
    radarStore.set({ "repo-1": snapshot({ lanes: [lane({ id: "lane-dark", name: "Dark mode", branch: "lf/dark-mode" })] }) });
    connectFakeHost({});
    render(<NewLaneDialog />);

    await userEvent.type(nameInput(), "dark mode");

    expect(screen.getByTestId("new-lane-duplicate")).toHaveTextContent("already has a lane named Dark mode.");
  });

  it("choosing_a_task_should_never_overwrite_a_typed_name", async () => {
    seedTasks();
    connectFakeHost({ "GET /api/tasks": { body: [loginTask, otherTask] } });
    render(<NewLaneDialog />);
    await userEvent.type(nameInput(), "my-own-name");

    await chooseTask("Fix OAuth login");
    expect(nameInput()).toHaveValue("my-own-name");

    await chooseTask("Write docs");
    expect(nameInput()).toHaveValue("my-own-name");

    await userEvent.clear(nameInput());
    await userEvent.click(screen.getByRole("button", { name: "Remove task API-12" }));
    expect(nameInput()).toHaveValue("Write docs");
  });

  it("open_from_a_task_should_preselect_it", () => {
    seedTasks();
    uiStore.set({ importSessions: null, scanFolder: null, initializeGit: null, newLane: { repositoryId: "repo-1", taskId: "task-login" }, commandMenuOpen: false, sidebarHidden: false });
    connectFakeHost({ "GET /api/tasks": { body: [loginTask, otherTask] } });
    render(<NewLaneDialog />);

    expect(taskChips()).toEqual(["API-12Fix OAuth login"]);
    expect(nameInput()).toHaveValue("Fix OAuth login");
    expect(derivedBranch()).toHaveTextContent("lf/api-12-fix-oauth-login");
  });

  it("create_lane_with_a_task_and_custom_branch_should_send_both", async () => {
    seedTasks();
    const fetcher = connectFakeHost({
      "GET /api/tasks": { body: [loginTask, otherTask] },
      "POST /api/tasks/task-login/start-lane": { body: { task: loginTask, laneId: "lane-task", sessionId: null, sessionError: null } },
      "GET /api/repos/repo-1/radar": { body: snapshot() }
    });
    render(<NewLaneDialog />);
    await chooseTask("Fix OAuth login");
    await userEvent.click(screen.getByRole("button", { name: "Edit branch" }));
    await userEvent.clear(screen.getByLabelText("Branch"));
    await userEvent.type(screen.getByLabelText("Branch"), "fix/oauth");

    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    await waitFor(() => expect(postedBody(fetcher, "/api/tasks/task-login/start-lane")).toEqual({ laneName: "Fix OAuth login", branchName: "fix/oauth", startAgent: false }));
  });

  it("create_lane_with_a_task_should_link_it_without_starting_an_agent", async () => {
    seedTasks();
    const fetcher = connectFakeHost({
      "GET /api/tasks": { body: [loginTask, otherTask] },
      "POST /api/tasks/task-login/start-lane": { body: { task: { ...loginTask, status: "in-progress", laneIds: ["lane-task"] }, laneId: "lane-task", sessionId: null, sessionError: null } },
      "GET /api/repos/repo-1/radar": { body: snapshot({ lanes: [lane({ id: "lane-task", name: "api-12-fix-oauth-login", branch: "lf/api-12-fix-oauth-login" })] }) }
    });
    render(<NewLaneDialog />);
    await chooseTask("Fix OAuth login");

    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    await waitFor(() => expect(uiStore.get().newLane).toBeNull());
    expect(postedBody(fetcher, "/api/tasks/task-login/start-lane")).toEqual({ laneName: "Fix OAuth login", startAgent: false });
    expect(postedBody(fetcher, "/api/repos/repo-1/lanes")).toBeUndefined();
    expect(postedBody(fetcher, "/api/tasks/task-login/lanes")).toBeUndefined();
    expect(postedBody(fetcher, "/api/agents")).toBeUndefined();
    expect(tasksStore.get().byId["task-login"].laneIds).toEqual(["lane-task"]);
    await waitFor(() => expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-task"));
  });

  it("create_lane_with_a_task_should_toast_and_keep_the_dialog_when_the_host_fails", async () => {
    seedTasks();
    const fetcher = connectFakeHost({
      "GET /api/tasks": { body: [loginTask, otherTask] },
      "POST /api/tasks/task-login/start-lane": { status: 409, body: { title: "Archived", detail: "The task is archived.", errorCode: "Task.Archived" } }
    });
    render(<NewLaneDialog />);
    await chooseTask("Fix OAuth login");

    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    await waitFor(() => expect(toast.error).toHaveBeenCalledWith("The lane for API-12 could not be created", expect.anything()));
    expect(uiStore.get().newLane).not.toBeNull();
    expect(postedBody(fetcher, "/api/repos/repo-1/lanes")).toBeUndefined();
    expect(screen.getByRole("button", { name: "Create lane" })).toBeEnabled();
  });

  it("changing_the_repository_should_drop_a_task_of_another_repository", async () => {
    seedTasks();
    repositoriesStore.set([repository, { ...repository, id: "repo-2", name: "other" }]);
    connectFakeHost({ "GET /api/tasks": { body: [loginTask, otherTask] } });
    render(<NewLaneDialog />);
    await chooseTask("Fix OAuth login");

    await userEvent.click(screen.getByRole("combobox", { name: "Repository" }));
    await userEvent.click(await screen.findByRole("option", { name: "other" }));

    expect(taskChips()).toEqual([]);
    expect(nameInput()).toHaveValue("");
  });

  it("create_lane_with_two_tasks_should_link_both_without_starting", async () => {
    seedTasks();
    const fetcher = connectFakeHost({
      "GET /api/tasks": { body: [loginTask, otherTask] },
      "POST /api/tasks/task-login/start-lane": { body: { task: loginTask, tasks: [loginTask, otherTask], laneId: "lane-task", sessionId: null, sessionError: null } },
      "GET /api/repos/repo-1/radar": { body: snapshot() }
    });
    render(<NewLaneDialog />);
    await chooseTask("Fix OAuth login");
    await chooseTask("Write docs");

    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    await waitFor(() => expect(postedBody(fetcher, "/api/tasks/task-login/start-lane")).toEqual({ laneName: "Fix OAuth login", additionalTaskIds: ["task-docs"], startAgent: false }));
    expect(fetcher.mock.calls.filter(([, init]) => init?.method === "POST")).toHaveLength(1);
  });
  it("layout_should_put_repository_base_and_title_in_the_header_then_the_name_and_one_property_row", async () => {
    seedTasks();
    uiStore.set({ importSessions: null, scanFolder: null, initializeGit: null, newLane: { repositoryId: "repo-1", taskId: "task-login" }, commandMenuOpen: false, sidebarHidden: false });
    connectFakeHost({ "GET /api/tasks": { body: [loginTask, otherTask] } });
    render(<NewLaneDialog />);

    const title = screen.getByRole("heading", { name: "New lane" });
    expect(title).toBeVisible();
    await waitFor(() => expect(nameInput()).toHaveFocus());
    const repositoryChip = screen.getByRole("combobox", { name: "Repository" });
    const baseChip = screen.getByRole("button", { name: "Base branch: main" });
    expect(repositoryChip).toHaveTextContent("chatly");
    expect(repositoryChip.compareDocumentPosition(baseChip) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(baseChip.compareDocumentPosition(title) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    const name = nameInput();
    expect(title.compareDocumentPosition(name) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(screen.queryByText("Name")).not.toBeInTheDocument();
    expect(screen.queryByText("Tasks")).not.toBeInTheDocument();
    const row = screen.getByTestId("new-lane-branch-line");
    expect(name.compareDocumentPosition(row) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    const editBranch = within(row).getByRole("button", { name: "Edit branch" });
    expect(editBranch).toHaveTextContent("lf/api-12-fix-oauth-login");
    const chips = within(row).getByRole("list", { name: "Tasks" });
    expect(editBranch.compareDocumentPosition(chips) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(within(chips).getAllByTestId("task-chip").map((chip) => chip.textContent)).toEqual(["API-12Fix OAuth login"]);
    expect(within(chips).getByRole("button", { name: "Add task" })).toHaveTextContent("");
    expect(screen.queryByRole("textbox", { name: "Task for the agent (optional)" })).not.toBeInTheDocument();
    expect(screen.queryByTestId("agent-model-picker")).not.toBeInTheDocument();
    expect(screen.queryByTestId("permission-mode-chip")).not.toBeInTheDocument();
    expect(screen.getAllByRole("button").filter((button) => button.dataset.variant === "default").map((button) => button.textContent)).toEqual(["Create lane"]);
    expect(screen.queryByRole("checkbox")).not.toBeInTheDocument();
  });

  it("task_chip_should_read_task_while_no_task_is_linked", () => {
    connectFakeHost({});
    render(<NewLaneDialog />);

    expect(screen.getByRole("button", { name: "Add task" })).toHaveTextContent("Task");
  });

  it("choosing_tasks_should_prefill_the_name_from_the_first_and_show_a_chip_per_task", async () => {
    seedTasks();
    connectFakeHost({ "GET /api/tasks": { body: [loginTask, otherTask] } });
    render(<NewLaneDialog />);

    await chooseTask("Fix OAuth login");
    expect(nameInput()).toHaveValue("Fix OAuth login");
    expect(taskChips()).toEqual(["API-12Fix OAuth login"]);

    await chooseTask("Write docs");
    expect(nameInput()).toHaveValue("Fix OAuth login");
    expect(taskChips()).toEqual(["API-12Fix OAuth login", "API-13Write docs"]);

    await userEvent.click(screen.getByRole("button", { name: "Remove task API-12" }));
    expect(nameInput()).toHaveValue("Write docs");
    await userEvent.click(screen.getByRole("button", { name: "Remove task API-13" }));
    expect(taskChips()).toEqual([]);
    expect(nameInput()).toHaveValue("");
  });

  it("command_t_should_open_the_task_picker", async () => {
    seedTasks();
    connectFakeHost({ "GET /api/tasks": { body: [loginTask, otherTask] } });
    render(<NewLaneDialog />);
    await userEvent.click(nameInput());

    await userEvent.keyboard("{Meta>}t{/Meta}");

    expect(await screen.findByRole("combobox", { name: "Search tasks" })).toHaveFocus();
    await userEvent.keyboard("docs{Enter}");
    expect(screen.getByRole("option", { name: /Write docs/ })).toHaveAttribute("aria-selected", "true");
    expect(taskChips()).toEqual(["API-13Write docs"]);
  });

  it("command_enter_should_create_the_lane", async () => {
    const fetcher = connectFakeHost({
      "POST /api/repos/repo-1/lanes": { status: 201, body: lane({ id: "lane-fix", name: "fix-login", branch: "lf/fix-login" }) },
      "GET /api/repos/repo-1/radar": { body: snapshot({ lanes: [lane({ id: "lane-fix", name: "fix-login", branch: "lf/fix-login" })] }) }
    });
    render(<NewLaneDialog />);
    await userEvent.type(nameInput(), "Fix login");

    await userEvent.keyboard("{Meta>}{Enter}{/Meta}");

    await waitFor(() => expect(postedBody(fetcher, "/api/repos/repo-1/lanes")).toEqual({ name: "Fix login" }));
    expect(postedBody(fetcher, "/api/agents")).toBeUndefined();
  });

  it("create_lane_with_a_task_should_send_the_chosen_base_branch", async () => {
    seedTasks();
    const fetcher = connectFakeHost({
      "GET /api/tasks": { body: [loginTask, otherTask] },
      "GET /api/repos/repo-1/branches": {
        body: {
          repositoryId: "repo-1",
          baseBranch: "main",
          branches: [
            { name: "main", headCommit: "a", isBase: true, isLane: false },
            { name: "release/1.0", headCommit: "b", isBase: false, isLane: false }
          ]
        }
      },
      "POST /api/tasks/task-login/start-lane": { body: { task: loginTask, laneId: "lane-task", sessionId: null, sessionError: null } },
      "GET /api/repos/repo-1/radar": { body: snapshot() }
    });
    render(<NewLaneDialog />);
    await chooseTask("Fix OAuth login");
    await userEvent.click(screen.getByRole("button", { name: "Base branch: main" }));
    await userEvent.click(await screen.findByRole("option", { name: "release/1.0" }));

    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    await waitFor(() => expect(postedBody(fetcher, "/api/tasks/task-login/start-lane")).toEqual({ laneName: "Fix OAuth login", baseBranch: "release/1.0", startAgent: false }));
  });

  it("derived_branch_should_skip_branches_that_already_exist", async () => {
    radarStore.set({
      "repo-1": snapshot({
        lanes: [lane({ id: "lane-a", name: "Fix login", branch: "lf/fix-login" }), lane({ id: "lane-b", name: "Fix login again", branch: "lf/fix-login-2" })]
      })
    });
    connectFakeHost({});
    render(<NewLaneDialog />);

    await userEvent.type(nameInput(), "Fix login");
    expect(derivedBranch()).toHaveTextContent("lf/fix-login-3");
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
    await userEvent.type(nameInput(), " now");
    expect(derivedBranch()).toHaveTextContent("lf/fix-login-now");
  });
});
