import { render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import { TopbarSlotContext } from "../../components/shell/TopbarSlot";
import { task } from "../../domain/tasks/taskFixtures";
import { initialTasksState, tasksStore } from "../../domain/tasks/taskStore";
import { hostStore, repositoriesStore } from "../../state/stores";
import { repository } from "../../test/fixtures";
import { TasksWorkspace } from "./TasksWorkspace";
import { forgetTaskViews } from "./taskViewMemory";

function view(repositoryId?: string) {
  render(
    <TooltipProvider>
      <TopbarSlotContext.Provider value={null}>
        <TasksWorkspace repositoryId={repositoryId} />
      </TopbarSlotContext.Provider>
    </TooltipProvider>
  );
}

describe("TasksWorkspace counts", () => {
  beforeEach(() => {
    forgetTaskViews();
    hostStore.set({ kind: "starting" });
    repositoriesStore.set([repository({ id: "repo-1" })]);
  });

  afterEach(() => {
    tasksStore.set(initialTasksState);
    repositoriesStore.set([]);
  });

  it.each([undefined, "repo-1"])("shows_no_numbers_until_tasks_are_loaded_for_scope_%s", (repositoryId) => {
    tasksStore.set({ ...initialTasksState, loading: true });

    view(repositoryId);

    expect(screen.queryByText(/open · /)).not.toBeInTheDocument();
  });

  it.each([undefined, "repo-1"])("shows_the_numbers_once_tasks_are_loaded_for_scope_%s", (repositoryId) => {
    tasksStore.set({ ...initialTasksState, loaded: true, byId: { "task-1": task() } });

    view(repositoryId);

    expect(screen.getByText(/^1 open · 0 done/)).toBeInTheDocument();
  });
});
