import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { task } from "../../domain/tasks/taskFixtures";
import { initialTasksState, tasksStore } from "../../domain/tasks/taskStore";
import { connectFakeHost } from "../../test/fakeHost";
import { repository, snapshot } from "../../test/fixtures";
import { repositoriesStore } from "../../state/stores";
import { StartLaneDialog } from "./StartLaneDialog";

const toast = vi.hoisted(() => ({ success: vi.fn(), error: vi.fn(), warning: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

const loginTask = task({ id: "task-login", number: 12, key: "API-12", title: "Fix OAuth login", status: "todo" });

function postedBody(fetcher: ReturnType<typeof connectFakeHost>, path: string): unknown {
  const request = fetcher.mock.calls.find(([url, init]) => new URL(String(url)).pathname === path && init?.method === "POST");
  return request ? JSON.parse(String(request[1]?.body)) : undefined;
}

describe("StartLaneDialog", () => {
  beforeEach(() => {
    window.location.hash = "";
    tasksStore.set({ ...initialTasksState, loaded: true, byId: { [loginTask.id]: loginTask } });
    repositoriesStore.set([]);
    toast.success.mockClear();
  });

  it("should_only_ask_for_the_branch_name", () => {
    connectFakeHost({});
    render(<StartLaneDialog task={loginTask} onClose={() => undefined} />);

    expect(screen.getByRole("textbox", { name: "Branch name" })).toHaveValue("api-12-fix-oauth-login");
    expect(screen.getAllByRole("textbox")).toHaveLength(1);
    expect(screen.queryByRole("combobox")).toBeNull();
    expect(screen.queryByTestId("agent-model-picker")).toBeNull();
  });

  it("create_lane_should_create_the_lane_without_an_agent_and_open_it", async () => {
    const onClose = vi.fn();
    const fetcher = connectFakeHost({
      "POST /api/tasks/task-login/start-lane": { body: { task: { ...loginTask, laneIds: ["lane-new"] }, tasks: [{ ...loginTask, laneIds: ["lane-new"] }], laneId: "lane-new", sessionId: null, sessionError: null } },
      "GET /api/repos/repo-1/radar": { body: snapshot() }
    });
    render(<StartLaneDialog task={loginTask} onClose={onClose} />);

    await userEvent.clear(screen.getByRole("textbox", { name: "Branch name" }));
    await userEvent.type(screen.getByRole("textbox", { name: "Branch name" }), "fix/oauth");
    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    await waitFor(() => expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-new"));
    expect(postedBody(fetcher, "/api/tasks/task-login/start-lane")).toEqual({ branchName: "fix/oauth", startAgent: false });
    expect(onClose).toHaveBeenCalled();
    expect(tasksStore.get().byId["task-login"].laneIds).toEqual(["lane-new"]);
  });

  it("should_show_repository_and_base_branch_in_the_header_and_the_task_as_a_chip", () => {
    repositoriesStore.set([repository({ id: "repo-1", name: "api", baseBranch: "main" })]);
    connectFakeHost({});
    render(<StartLaneDialog task={loginTask} onClose={() => undefined} />);

    const repositoryChip = screen.getByRole("combobox", { name: "Repository" });
    const base = screen.getByRole("button", { name: "Base branch: main" });
    const title = screen.getByRole("heading", { name: "New lane" });
    expect(repositoryChip).toHaveTextContent("api");
    expect(repositoryChip).toBeDisabled();
    expect(repositoryChip.compareDocumentPosition(base) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(base.compareDocumentPosition(title) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(screen.getByTestId("task-chip")).toHaveTextContent("API-12Fix OAuth login");
    expect(screen.getByRole("button", { name: "Create lane" })).toHaveAttribute("aria-keyshortcuts", "Meta+Enter");
  });

  it("command_enter_should_create_the_lane", async () => {
    const fetcher = connectFakeHost({
      "POST /api/tasks/task-login/start-lane": { body: { task: loginTask, tasks: [loginTask], laneId: "lane-new", sessionId: null, sessionError: null } },
      "GET /api/repos/repo-1/radar": { body: snapshot() }
    });
    render(<StartLaneDialog task={loginTask} onClose={() => undefined} />);

    await userEvent.click(screen.getByRole("textbox", { name: "Branch name" }));
    await userEvent.keyboard("{Meta>}{Enter}{/Meta}");

    await waitFor(() => expect(postedBody(fetcher, "/api/tasks/task-login/start-lane")).toEqual({ branchName: "api-12-fix-oauth-login", startAgent: false }));
  });

  it("an_empty_branch_should_show_the_error_under_the_row", async () => {
    const fetcher = connectFakeHost({});
    render(<StartLaneDialog task={loginTask} onClose={() => undefined} />);

    await userEvent.clear(screen.getByRole("textbox", { name: "Branch name" }));
    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    expect(screen.getByRole("alert")).toHaveTextContent("Enter a branch name.");
    expect(screen.getByRole("textbox", { name: "Branch name" })).toHaveAccessibleDescription("Enter a branch name.");
    expect(fetcher.mock.calls.some(([, init]) => init?.method === "POST")).toBe(false);
  });
});
