import { useState } from "react";
import { act, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { Repository } from "../../api/types/repositories";
import type { TaskContract } from "../../api/types/tasks";
import { closeNewTask, newTaskStore } from "../../domain/tasks/newTask";
import { task } from "../../domain/tasks/taskFixtures";
import { initialTasksState, tasksStore } from "../../domain/tasks/taskStore";
import { repositoriesStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { TaskPicker } from "./TaskPicker";

const repository: Repository = { id: "repo-1", name: "chatly", path: "/repo", baseBranch: "main", mainLaneId: "main-repo-1", registeredAt: "", taskPrefix: "API" };

const tasks = [
  task({ id: "task-linked", number: 1, key: "API-1", title: "Linked work", laneIds: ["lane-1", "lane-2"], status: "in-progress" }),
  task({ id: "task-open", number: 2, key: "API-2", title: "Fix login", status: "todo" }),
  task({ id: "task-done", number: 3, key: "API-3", title: "Finished login", status: "done" })
];

function Harness({ initial = [], target = repository, onChange = () => undefined }: { initial?: TaskContract[]; target?: Repository; onChange?: (tasks: TaskContract[]) => void }) {
  const [value, setValue] = useState<TaskContract[]>(initial);
  const [open, setOpen] = useState(false);
  return (
    <TaskPicker
      repository={target}
      value={value}
      open={open}
      onOpenChange={setOpen}
      onChange={(next) => {
        setValue(next);
        onChange(next);
      }}
    />
  );
}

function rows(): string[] {
  const list = screen.queryByRole("listbox", { name: "Tasks" });
  return list ? within(list).getAllByRole("option").map((row) => row.textContent ?? "") : [];
}

function newTaskRequest() {
  const request = newTaskStore.get();
  if (!request) {
    throw new Error("No new task request.");
  }

  return request;
}

describe("TaskPicker", () => {
  beforeEach(() => {
    tasksStore.set({ ...initialTasksState, loaded: true, byId: Object.fromEntries(tasks.map((candidate) => [candidate.id, candidate])) });
    repositoriesStore.set([repository]);
    closeNewTask();
  });

  it("lists_open_tasks_with_laneless_tasks_first_and_shows_their_status", async () => {
    connectFakeHost({ "GET /api/tasks": { body: tasks } });
    render(<Harness />);

    await userEvent.click(screen.getByRole("button", { name: "Add task" }));

    expect(rows()).toEqual(["API-2Fix loginTo do", "API-1Linked workIn progress", "New task"]);
    expect(screen.getByRole("combobox", { name: "Search tasks" })).toHaveFocus();
  });

  it("finds_done_tasks_through_search_and_toggles_them_with_the_keyboard_while_staying_open", async () => {
    connectFakeHost({ "GET /api/tasks": { body: tasks } });
    const onChange = vi.fn();
    render(<Harness onChange={onChange} />);
    await userEvent.click(screen.getByRole("button", { name: "Add task" }));

    await userEvent.type(screen.getByRole("combobox", { name: "Search tasks" }), "login");
    expect(rows()).toEqual(["API-2Fix loginTo do", "API-3Finished loginDone", "New task"]);
    await userEvent.keyboard("{ArrowDown}{Enter}");

    expect(onChange).toHaveBeenLastCalledWith([expect.objectContaining({ id: "task-done" })]);
    expect(screen.getByRole("listbox", { name: "Tasks" })).toHaveAttribute("aria-multiselectable", "true");
    expect(screen.getByRole("option", { name: /Finished login/ })).toHaveAttribute("aria-selected", "true");
    await userEvent.keyboard("{ArrowUp}{Enter}");

    expect(onChange).toHaveBeenLastCalledWith([expect.objectContaining({ id: "task-done" }), expect.objectContaining({ id: "task-open" })]);
  });

  it("removes_a_selected_task_when_clicked_again", async () => {
    connectFakeHost({ "GET /api/tasks": { body: tasks } });
    const onChange = vi.fn();
    render(<Harness initial={[tasks[1], tasks[0]]} onChange={onChange} />);
    await userEvent.click(screen.getByRole("button", { name: "Add task" }));

    await userEvent.click(screen.getByRole("option", { name: /Fix login/ }));

    expect(onChange).toHaveBeenLastCalledWith([expect.objectContaining({ id: "task-linked" })]);
  });

  it("shows_a_filled_checkbox_for_selected_tasks", async () => {
    connectFakeHost({ "GET /api/tasks": { body: tasks } });
    render(<Harness initial={[tasks[1]]} />);

    await userEvent.click(screen.getByRole("button", { name: "Add task" }));

    const selected = screen.getByRole("option", { name: /Fix login/ });
    expect(selected).toHaveAttribute("aria-checked", "true");
    expect(within(selected).getByTestId("task-picker-checkbox")).toHaveAttribute("data-state", "checked");
    expect(within(screen.getByRole("option", { name: /Linked work/ })).getByTestId("task-picker-checkbox")).toHaveAttribute("data-state", "unchecked");
    expect(screen.queryByRole("button", { name: "Clear" })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Done" })).not.toBeInTheDocument();
  });

  it("opens_the_task_create_dialog_with_the_repository_and_the_search_as_title", async () => {
    const fetcher = connectFakeHost({ "GET /api/tasks": { body: tasks } });
    render(<Harness />);
    await userEvent.click(screen.getByRole("button", { name: "Add task" }));

    await userEvent.type(screen.getByRole("combobox", { name: "Search tasks" }), "Add dark mode");
    expect(rows()).toEqual(["New task"]);
    await userEvent.keyboard("{Enter}");

    expect(newTaskRequest()).toMatchObject({ repositoryId: "repo-1", status: "todo", title: "Add dark mode" });
    expect(screen.queryByRole("listbox", { name: "Tasks" })).not.toBeInTheDocument();
    expect(fetcher.mock.calls.some(([, init]) => init?.method === "POST")).toBe(false);
  });

  it("opens_the_task_create_dialog_without_a_title_when_the_search_is_empty", async () => {
    connectFakeHost({ "GET /api/tasks": { body: tasks } });
    render(<Harness target={{ ...repository, taskPrefix: null }} />);
    await userEvent.click(screen.getByRole("button", { name: "Add task" }));

    await userEvent.click(screen.getByRole("option", { name: "New task" }));

    expect(newTaskRequest()).toEqual(expect.objectContaining({ repositoryId: "repo-1", status: "todo" }));
    expect(newTaskRequest().title).toBeUndefined();
  });

  it("selects_a_created_task_and_reopens_the_list", async () => {
    connectFakeHost({ "GET /api/tasks": { body: tasks } });
    const onChange = vi.fn();
    render(<Harness initial={[tasks[1]]} onChange={onChange} />);
    await userEvent.click(screen.getByRole("button", { name: "Add task" }));
    await userEvent.click(screen.getByRole("option", { name: "New task" }));
    const created = task({ id: "task-new", number: 4, key: "API-4", title: "Add dark mode", status: "todo" });

    act(() => {
      tasksStore.set((current) => ({ ...current, byId: { ...current.byId, [created.id]: created } }));
      newTaskRequest().onCreated?.(created);
    });
    act(() => newTaskRequest().onClosed?.());

    expect(onChange).toHaveBeenLastCalledWith([expect.objectContaining({ id: "task-open" }), expect.objectContaining({ id: "task-new" })]);
    expect(screen.getByRole("option", { name: /Add dark mode/ })).toHaveAttribute("aria-selected", "true");
    expect(screen.getByRole("combobox", { name: "Search tasks" })).toHaveFocus();
  });

  it("keeps_the_selection_when_the_create_dialog_is_cancelled", async () => {
    connectFakeHost({ "GET /api/tasks": { body: tasks } });
    const onChange = vi.fn();
    render(<Harness initial={[tasks[1]]} onChange={onChange} />);
    await userEvent.click(screen.getByRole("button", { name: "Add task" }));
    await userEvent.click(screen.getByRole("option", { name: "New task" }));

    act(() => newTaskRequest().onClosed?.());

    expect(onChange).not.toHaveBeenCalled();
    expect(screen.getByRole("listbox", { name: "Tasks" })).toBeInTheDocument();
  });

  it("offers_no_inline_creation_for_an_unmatched_title", async () => {
    connectFakeHost({ "GET /api/tasks": { body: tasks } });
    render(<Harness target={{ ...repository, taskPrefix: null }} />);
    await userEvent.click(screen.getByRole("button", { name: "Add task" }));

    await userEvent.type(screen.getByRole("combobox", { name: "Search tasks" }), "Brand new");

    expect(rows()).toEqual(["New task"]);
    expect(screen.getByText("No tasks match your search.")).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /Task prefix/ })).not.toBeInTheDocument();
  });

  it("lists_selected_tasks_first_even_when_they_are_closed", async () => {
    connectFakeHost({ "GET /api/tasks": { body: tasks } });
    render(<Harness initial={[tasks[2]]} />);

    await userEvent.click(screen.getByRole("button", { name: "Add task" }));

    expect(rows()).toEqual(["API-3Finished loginDone", "API-2Fix loginTo do", "API-1Linked workIn progress", "New task"]);
  });

  it("is_disabled_without_a_repository", () => {
    connectFakeHost({});
    render(<TaskPicker repository={undefined} value={[]} open={false} onOpenChange={() => undefined} onChange={() => undefined} />);

    expect(screen.getByRole("button", { name: "Add task" })).toBeDisabled();
  });
});
