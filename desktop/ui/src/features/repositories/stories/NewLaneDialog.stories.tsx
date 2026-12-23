import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect, useState } from "react";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { ariaKeyShortcuts, keyParts } from "@/lib/keys";
import type { ApiClient } from "../../../api/apiClient";
import type { Repository } from "../../../api/types/repositories";
import type { TaskContract } from "../../../api/types/tasks";
import { agentCatalogStore, initialAgentCatalogState } from "../../../domain/agentCatalog/agentCatalogStore";
import { task } from "../../../domain/tasks/taskFixtures";
import { initialTasksState, tasksStore } from "../../../domain/tasks/taskStore";
import { hostStore, radarStore, repositoriesStore, settingsStore, uiStore } from "../../../state/stores";
import { agentCatalog, agentModels, catalogAgent, codexAgent, repository, settings, snapshot } from "../../../test/fixtures";
import { agentModelsStore } from "../../../domain/agentModels/agentModels";
import { AppDialogs } from "../../../app/AppDialogs";
import { closeNewTask } from "../../../domain/tasks/newTask";

interface Scenario {
  repository: Repository;
  repositories?: Repository[];
  tasks: TaskContract[];
  taskId?: string;
}

const api = repository({ id: "repo-1", name: "api-gateway", taskPrefix: "API" });
const website = repository({ id: "repo-3", name: "website", path: "/code/website", taskPrefix: null });

const storyTasks = [
  task({ id: "task-12", number: 12, key: "API-12", title: "Fix OAuth token refresh after provider timeouts", status: "todo" }),
  task({ id: "task-14", number: 14, key: "API-14", title: "Rate limit the public search endpoint", status: "backlog", updatedAt: "2026-12-18T11:00:00Z" }),
  task({ id: "task-9", number: 9, key: "API-9", title: "Split the session middleware", status: "in-progress", laneIds: ["lane-a"] }),
  task({ id: "task-7", number: 7, key: "API-7", title: "Review retry headers", status: "review", laneIds: ["lane-b", "lane-c"] }),
  task({ id: "task-3", number: 3, key: "API-3", title: "Ship the gateway health check", status: "done" })
];

function buildClient(scenario: Scenario): ApiClient {
  return {
    getTasks: async () => scenario.tasks,
    getRepositoryBranches: async () => ({ baseBranch: "main", branches: [{ name: "main", headCommit: "a", isBase: true, isLane: false }] }),
    getPendingInputs: async () => [],
    getRepositoryLabels: async () => []
  } as unknown as ApiClient;
}

function seed(scenario: Scenario) {
  hostStore.set({ kind: "connected", client: buildClient(scenario), streamConnected: true });
  Element.prototype.scrollIntoView ??= () => undefined;
  agentCatalogStore.set({ ...initialAgentCatalogState, loaded: true, catalog: agentCatalog({ agents: [catalogAgent(), codexAgent()] }) });
  agentModelsStore.set({ agents: agentModels(), loading: false, refreshing: false });
  repositoriesStore.set(scenario.repositories ?? [scenario.repository]);
  settingsStore.set(settings());
  radarStore.set({ [scenario.repository.id]: snapshot({ repositoryId: scenario.repository.id, lanes: [] }) });
  tasksStore.set({ ...initialTasksState, loaded: true, byId: Object.fromEntries(scenario.tasks.map((candidate) => [candidate.id, candidate])) });
  uiStore.set((current) => ({ ...current, newLane: { repositoryId: scenario.repository.id, ...(scenario.taskId && { taskId: scenario.taskId }) } }));
}

function reset() {
  closeNewTask();
  uiStore.set((current) => ({ ...current, newLane: null }));
  hostStore.set({ kind: "starting" });
  agentCatalogStore.set(initialAgentCatalogState);
  repositoriesStore.set([]);
  radarStore.set({});
  tasksStore.set(initialTasksState);
}

function Seeded({ scenario }: { scenario: Scenario }) {
  useState(() => seed(scenario));
  useEffect(() => reset, []);
  return <AppDialogs />;
}

const meta = {
  title: "App/Repositories/Dialogs/New lane",
  component: Seeded,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component:
          "New lane dialog, laid out like every create dialog: a breadcrumb of the repository and base branch pickers before the title, the name without a heading, then one property row with the derived lf/ branch chip (click edits it) and the linked task chips. Create lane only creates the worktree; its tooltip shows ⌘↵. The agent, model and permission mode are chosen in the lane. The name field has the first focus. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof Seeded>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Empty: Story = {
  args: { scenario: { repository: api, tasks: storyTasks } },
  play: async ({ canvasElement }) => {
    const page = within(canvasElement.ownerDocument.body);
    const dialog = within(await page.findByRole("dialog", { name: "New lane" }));
    await expect(dialog.getByRole("combobox", { name: "Repository" })).toHaveTextContent("api-gateway");
    await expect(dialog.getByRole("button", { name: "Base branch: main" })).toBeVisible();
    await expect(within(dialog.getByTestId("new-lane-branch-line")).getByRole("button", { name: "Edit branch" })).toBeVisible();
    await expect(dialog.queryAllByTestId("task-chip")).toHaveLength(0);
    await waitFor(() => expect(dialog.getByLabelText("Name")).toHaveFocus());
    await expect(dialog.queryByTestId("agent-model-picker")).toBeNull();
    await expect(dialog.getByRole("button", { name: "Add task" })).toHaveTextContent("Task");
    await expect(dialog.getByRole("button", { name: "Create lane" })).toHaveAttribute("aria-keyshortcuts", ariaKeyShortcuts(keyParts({ key: "↵", mod: true })));
    await expect(dialog.getByRole("button", { name: "Create lane" })).toHaveTextContent(/^Create lane$/);
  }
};

export const EmptyLight: Story = {
  globals: { theme: "light" },
  args: Empty.args,
  play: Empty.play
};

async function chooseTwoTasks(canvasElement: HTMLElement) {
  const page = within(canvasElement.ownerDocument.body);
  const dialog = within(await page.findByRole("dialog", { name: "New lane" }));
  await userEvent.click(dialog.getByRole("button", { name: "Add task" }));
  await userEvent.click(await page.findByRole("option", { name: /API-14/ }));
  await userEvent.keyboard("{Escape}");
  await expect(dialog.getAllByTestId("task-chip")).toHaveLength(2);
}

export const TwoTasks: Story = {
  args: { scenario: { repository: api, tasks: storyTasks, taskId: "task-12" } },
  play: async ({ canvasElement }) => chooseTwoTasks(canvasElement)
};

export const TwoTasksLight: Story = {
  globals: { theme: "light" },
  args: TwoTasks.args,
  play: TwoTasks.play
};

export const NarrowWindow: Story = {
  globals: { viewport: { value: "mobile2", isRotated: false } },
  args: TwoTasks.args,
  play: TwoTasks.play
};

export const NarrowWindowLight: Story = {
  globals: { theme: "light", viewport: { value: "mobile2", isRotated: false } },
  args: TwoTasks.args,
  play: TwoTasks.play
};

const withTask: Scenario = { repository: api, tasks: storyTasks, taskId: "task-12" };

export const TaskChosen: Story = {
  args: { scenario: withTask },
  play: async ({ canvasElement }) => {
    const page = within(canvasElement.ownerDocument.body);
    const dialog = within(await page.findByRole("dialog", { name: "New lane" }));
    await expect(dialog.getByTestId("task-chip")).toHaveTextContent("API-12");
    await expect(dialog.getByLabelText("Name")).toHaveValue("Fix OAuth token refresh after provider timeouts");
    await expect(dialog.getByTestId("new-lane-derived-branch")).toHaveTextContent(/^lf\/api-12-fix-oauth-token-refresh/);
  }
};

export const TaskChosenLight: Story = {
  globals: { theme: "light" },
  args: { scenario: withTask },
  play: TaskChosen.play
};

export const TaskPickerOpen: Story = {
  args: { scenario: { repository: api, tasks: storyTasks, taskId: "task-12" } },
  play: async ({ canvasElement }) => {
    const page = within(canvasElement.ownerDocument.body);
    const dialog = within(await page.findByRole("dialog", { name: "New lane" }));
    await userEvent.click(dialog.getByRole("button", { name: "Add task" }));
    const list = within(await page.findByRole("listbox", { name: "Tasks" }));
    await expect(list.getAllByRole("option")).toHaveLength(5);
    await expect(list.getByRole("option", { name: /API-12/ })).toHaveAttribute("aria-selected", "true");
    await expect(within(list.getByRole("option", { name: /API-12/ })).getByTestId("task-picker-checkbox")).toHaveAttribute("data-state", "checked");
    await waitFor(() => expect(list.getByRole("option", { name: "New task" })).toBeVisible());
  }
};

export const TaskPickerOpenLight: Story = {
  globals: { theme: "light" },
  args: TaskPickerOpen.args,
  play: TaskPickerOpen.play
};

async function createFromPicker(canvasElement: HTMLElement, search: string) {
  const page = within(canvasElement.ownerDocument.body);
  const dialog = within(await page.findByRole("dialog", { name: "New lane" }));
  await userEvent.click(dialog.getByRole("button", { name: "Add task" }));
  await userEvent.type(await page.findByRole("combobox", { name: "Search tasks" }), search);
  await userEvent.click(await page.findByRole("option", { name: "New task" }));
  return within(await page.findByRole("dialog", { name: "New task" }));
}

export const TaskCreateFromPicker: Story = {
  args: { scenario: { repository: api, tasks: storyTasks } },
  play: async ({ canvasElement }) => {
    const create = await createFromPicker(canvasElement, "Add gateway metrics");
    await expect(create.getByLabelText("Title")).toHaveValue("Add gateway metrics");
    await expect(create.getByRole("combobox", { name: "Status" })).toHaveTextContent("To do");
    await expect(create.getByRole("combobox", { name: "Repository" })).toHaveTextContent("api-gateway");
  }
};

export const TaskCreateFromPickerLight: Story = {
  globals: { theme: "light" },
  args: TaskCreateFromPicker.args,
  play: TaskCreateFromPicker.play
};

export const TaskPickerEmpty: Story = {
  args: { scenario: { repository: api, tasks: [] } },
  play: async ({ canvasElement }) => {
    const page = within(canvasElement.ownerDocument.body);
    const dialog = within(await page.findByRole("dialog", { name: "New lane" }));
    await userEvent.click(dialog.getByRole("button", { name: "Add task" }));
    const empty = await page.findByText("No open tasks in this repository.");
    await waitFor(() => expect(empty).toBeVisible());
    await waitFor(() => expect(page.getByRole("option", { name: "New task" })).toBeVisible());
  }
};

export const TaskCreateWithoutPrefix: Story = {
  args: { scenario: { repository: website, tasks: [] } },
  play: async ({ canvasElement }) => {
    const create = await createFromPicker(canvasElement, "Redesign the footer");
    await expect(create.getByText(/need a prefix, like/)).toBeVisible();
    await expect(create.getByRole("button", { name: "Task prefix: No prefix" })).toBeVisible();
    await expect(create.getByRole("button", { name: /^Create task/ })).toBeDisabled();
  }
};

async function newLane(canvasElement: HTMLElement) {
  const page = within(canvasElement.ownerDocument.body);
  return { page, dialog: within(await page.findByRole("dialog", { name: "New lane" })) };
}

export const StackedNewTask: Story = {
  args: TaskCreateFromPicker.args,
  play: async ({ canvasElement }) => {
    const create = await createFromPicker(canvasElement, "Add gateway metrics");
    await expect(create.getByLabelText("Title")).toHaveValue("Add gateway metrics");
    const doc = canvasElement.ownerDocument;
    await waitFor(() => expect(doc.querySelectorAll("[data-slot=dialog-content][data-behind]")).toHaveLength(1));
    await expect(doc.querySelector("[data-slot=dialog-content][data-behind]")).toHaveTextContent("New lane");
    await expect(doc.querySelector("[data-slot=dialog-overlay][data-stacked]")).not.toBeNull();
  }
};

export const StackedNewTaskLight: Story = { ...StackedNewTask, globals: { theme: "light" } };






export const BranchEdited: Story = {
  args: { scenario: { repository: api, tasks: storyTasks } },
  play: async ({ canvasElement }) => {
    const { dialog } = await newLane(canvasElement);
    await userEvent.type(dialog.getByLabelText("Name"), "Gateway metrics: p99 per route");
    await expect(dialog.getByTestId("new-lane-derived-branch")).toHaveTextContent("lf/gateway-metrics-p99-per-route");
    await userEvent.click(dialog.getByRole("button", { name: "Edit branch" }));
    const branch = dialog.getByLabelText("Branch");
    await userEvent.clear(branch);
    await userEvent.type(branch, "main");
    await waitFor(() => expect(dialog.getByRole("alert")).toHaveTextContent("A branch with this name already exists."));
    await expect(dialog.getByRole("button", { name: "Reset to lf/gateway-metrics-p99-per-route" })).toBeVisible();
  }
};

export const BranchEditedLight: Story = { ...BranchEdited, globals: { theme: "light" } };


export const NoRepositories: Story = {
  args: { scenario: { repository: api, repositories: [], tasks: [] } },
  play: async ({ canvasElement }) => {
    const { dialog } = await newLane(canvasElement);
    await expect(dialog.getByRole("button", { name: "Add a repository" })).toBeVisible();
    await expect(dialog.queryByRole("navigation", { name: "Lane location" })).toBeNull();
  }
};

export const NoRepositoriesLight: Story = { ...NoRepositories, globals: { theme: "light" } };
