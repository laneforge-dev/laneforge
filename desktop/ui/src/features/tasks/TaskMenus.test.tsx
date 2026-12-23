import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { useState } from "react";
import { beforeEach, describe, expect, it } from "vitest";
import type { TaskStatus } from "../../api/types/tasks";
import { task } from "../../domain/tasks/taskFixtures";
import { initialTasksState, tasksStore } from "../../domain/tasks/taskStore";
import { useStore } from "../../state/createStore";
import { connectFakeHost } from "../../test/fakeHost";
import { TaskBoard } from "./TaskBoard";
import { TaskList } from "./TaskList";

const moving = task({ id: "task-1", status: "in-progress", revision: 3 });

function Board() {
  const tasks = Object.values(useStore(tasksStore).byId);
  return <TaskBoard tasks={tasks} allTasks={tasks} showCancelled={false} lanes={new Map()} onOpen={() => undefined} onStartLane={() => undefined} onNewTask={() => undefined} />;
}

function List() {
  const tasks = Object.values(useStore(tasksStore).byId);
  const [collapsed, setCollapsed] = useState<TaskStatus[]>([]);
  return <TaskList tasks={tasks} collapsed={collapsed} onCollapsedChange={setCollapsed} lanes={new Map()} onOpen={() => undefined} onStartLane={() => undefined} onNewTask={() => undefined} />;
}

async function moveToToDoWithTheKeyboard() {
  const trigger = screen.getByRole("button", { name: "More actions for API-1" });
  trigger.focus();
  await userEvent.keyboard("{Enter}");
  const status = await screen.findByRole("menuitem", { name: /Status$/ });
  status.focus();
  await userEvent.keyboard("{ArrowRight}");
  const todo = await screen.findByRole("menuitemradio", { name: /To do$/ });
  todo.focus();
  await userEvent.keyboard("{Enter}");
}

function expectFocusOnTheMovedTrigger(container: string) {
  const trigger = screen.getByRole("button", { name: "More actions for API-1" });
  expect(trigger.closest(container)).not.toBeNull();
  expect(document.activeElement).toBe(trigger);
}

describe("TaskActionsMenu focus after a status change", () => {
  beforeEach(() => {
    tasksStore.set({ ...initialTasksState, loaded: true, byId: { [moving.id]: moving } });
    connectFakeHost({ "POST /api/tasks/task-1/move": { body: { ...moving, status: "todo", revision: 4 } } });
  });

  it("returns_focus_to_the_card_menu_trigger_in_its_new_column", async () => {
    render(<Board />);

    await moveToToDoWithTheKeyboard();

    await waitFor(() => expectFocusOnTheMovedTrigger('[data-status="todo"]'));
    await userEvent.keyboard("{Escape}");
    expectFocusOnTheMovedTrigger('[data-status="todo"]');
  });

  it("returns_focus_to_the_row_menu_trigger_in_its_new_group", async () => {
    render(<List />);

    await moveToToDoWithTheKeyboard();

    await waitFor(() => expectFocusOnTheMovedTrigger('[data-flip-group="todo"]'));
    await userEvent.keyboard("{Escape}");
    expectFocusOnTheMovedTrigger('[data-flip-group="todo"]');
  });
});
