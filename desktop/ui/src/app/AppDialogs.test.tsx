import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { closeNewTask, newTaskStore } from "../domain/tasks/newTask";
import { task } from "../domain/tasks/taskFixtures";
import { initialTasksState, tasksStore } from "../domain/tasks/taskStore";
import { radarStore, repositoriesStore, settingsStore, uiStore } from "../state/stores";
import { connectFakeHost } from "../test/fakeHost";
import { settings } from "../test/fixtures";
import { AppDialogs } from "./AppDialogs";

const toast = vi.hoisted(() => ({ success: vi.fn(), error: vi.fn(), warning: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

const repository = { id: "repo-1", name: "chatly", path: "/repo", baseBranch: "main", mainLaneId: "main-repo-1", registeredAt: "", taskPrefix: "API" };
const existing = task({ id: "task-login", number: 12, key: "API-12", title: "Fix OAuth login", status: "todo" });

function newLaneDialog(): HTMLElement {
  return screen.getByRole("dialog", { name: "New lane" });
}

function newTaskDialog(): HTMLElement | null {
  return screen.queryByRole("dialog", { name: "New task" });
}

async function openCreateFromPicker(search: string) {
  await userEvent.click(within(newLaneDialog()).getByRole("button", { name: "Add task" }));
  if (search) {
    await userEvent.type(await screen.findByRole("combobox", { name: "Search tasks" }), search);
  }
  await userEvent.click(await screen.findByRole("option", { name: "New task" }));
  return screen.findByRole("dialog", { name: "New task" });
}

describe("AppDialogs", () => {
  beforeEach(() => {
    repositoriesStore.set([repository]);
    radarStore.set({});
    settingsStore.set(settings({ defaultMode: "plan" }));
    uiStore.set({ importSessions: null, scanFolder: null, initializeGit: null, newLane: { repositoryId: "repo-1" }, commandMenuOpen: false, sidebarHidden: false });
    tasksStore.set({ ...initialTasksState, loaded: true, byId: { [existing.id]: existing } });
    closeNewTask();
    window.location.hash = "";
  });

  it("opens_the_task_create_dialog_above_the_new_lane_dialog_with_repository_title_and_todo", async () => {
    connectFakeHost({ "GET /api/tasks": { body: [existing] } });
    render(<AppDialogs />);

    const dialog = await openCreateFromPicker("Add dark mode");

    expect(within(dialog).getByLabelText("Title")).toHaveValue("Add dark mode");
    expect(within(dialog).getByRole("combobox", { name: "Repository" })).toHaveTextContent("chatly");
    expect(within(dialog).getByRole("combobox", { name: "Status" })).toHaveTextContent("To do");
    expect(within(dialog).getByLabelText("Title")).toHaveFocus();
    expect(uiStore.get().newLane).not.toBeNull();
    expect(screen.queryByRole("dialog", { name: "New lane" })).not.toBeInTheDocument();
    expect(document.querySelectorAll('[role="dialog"]')).toHaveLength(2);
  });

  it("escape_closes_only_the_task_create_dialog_and_keeps_the_selection", async () => {
    const fetcher = connectFakeHost({ "GET /api/tasks": { body: [existing] } });
    render(<AppDialogs />);
    await openCreateFromPicker("Add dark mode");

    await userEvent.keyboard("{Escape}");

    await waitFor(() => expect(newTaskDialog()).not.toBeInTheDocument());
    expect(newLaneDialog()).toBeInTheDocument();
    expect(uiStore.get().newLane).not.toBeNull();
    expect(newTaskStore.get()).toBeNull();
    expect(await screen.findByRole("combobox", { name: "Search tasks" })).toHaveFocus();
    expect(within(newLaneDialog()).queryAllByTestId("task-chip")).toHaveLength(0);
    expect(fetcher.mock.calls.some(([, init]) => init?.method === "POST")).toBe(false);
  });

  it("selects_the_created_task_for_the_lane_and_returns_to_the_picker", async () => {
    const created = task({ id: "task-new", number: 13, key: "API-13", title: "Add dark mode", status: "todo" });
    const fetcher = connectFakeHost({ "GET /api/tasks": { body: [existing] }, "POST /api/tasks": { status: 201, body: created } });
    render(<AppDialogs />);
    await openCreateFromPicker("Add dark mode");

    await userEvent.keyboard("{Meta>}{Enter}{/Meta}");

    await waitFor(() => expect(newTaskDialog()).not.toBeInTheDocument());
    const request = fetcher.mock.calls.find(([url, init]) => new URL(String(url)).pathname === "/api/tasks" && init?.method === "POST");
    expect(JSON.parse(String(request?.[1]?.body))).toMatchObject({ repositoryId: "repo-1", title: "Add dark mode", status: "todo" });
    expect(screen.getAllByTestId("task-chip").map((chip) => chip.textContent)).toEqual(["API-13Add dark mode"]);
    expect(await screen.findByRole("option", { name: /Add dark mode/ })).toHaveAttribute("aria-selected", "true");
    expect(newLaneDialog()).toBeInTheDocument();
  });
});
