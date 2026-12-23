import { useEffect, useState } from "react";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { ApiError } from "../../../api/apiError";
import type { ApiClient } from "../../../api/apiClient";
import type { Repository } from "../../../api/types/repositories";
import type { TaskContract, TaskLabel } from "../../../api/types/tasks";
import { agentCatalogStore, initialAgentCatalogState } from "../../../domain/agentCatalog/agentCatalogStore";
import { agentModelsStore } from "../../../domain/agentModels/agentModels";
import { boardTasks, gitHubIssue, task, taskLabel } from "../../../domain/tasks/taskFixtures";
import { initialTasksState, issueRepositoriesStore, labelsStore, tasksStore, type TasksState } from "../../../domain/tasks/taskStore";
import type { RemovedTasksKind } from "../../../router/route";
import { hostStore, radarStore, repositoriesStore, settingsStore } from "../../../state/stores";
import { agentCatalog, agentModels, catalogAgent, codexAgent, lane, mainLane, repository, settings, snapshot } from "../../../test/fixtures";
import { RepositoryTasksTab } from "../RepositoryTasksTab";
import { TasksPage } from "../TasksPage";
import { forgetDescriptionDrafts } from "../descriptionDrafts";
import { forgetTaskViews } from "../taskViewMemory";

interface Scenario {
  tasks: Partial<TasksState>;
  repositories: Repository[];
  taskId?: string | null;
  repositoryTab?: string;
  getTask?: (id: string) => Promise<TaskContract>;
  labels?: TaskLabel[];
  removed?: RemovedTasksKind;
  archived?: TaskContract[];
  trashed?: TaskContract[];
  issueRepositoriesFail?: boolean;
  width?: number;
}

export const api = repository({ id: "repo-1", name: "api-gateway", taskPrefix: "API" });

export const web = repository({ id: "repo-2", name: "web-app", path: "/code/web-app", taskPrefix: "WEB" });

export const website = repository({ id: "repo-3", name: "website", path: "/code/website", taskPrefix: null });

export function loaded(tasks: TaskContract[]): Partial<TasksState> {
  return { loaded: true, byId: Object.fromEntries(tasks.map((task) => [task.id, task])) };
}

const day = 24 * 60 * 60 * 1000;

function daysAgo(days: number): string {
  return new Date(Date.now() - days * day).toISOString();
}

export const storyTasks = [
  ...boardTasks(),
  task({ id: "task-14", number: 14, key: "API-14", title: "Surface refresh errors in the client SDK", status: "review", priority: "high", rank: "b", laneIds: ["lane-oauth"], checklist: { done: 1, total: 2 } })
];

export const longNameTasks = [
  task({ title: "Refreshhandler".repeat(12), labels: [taskLabel({ name: "a label with 21 chars", color: "#000000" }), taskLabel({ id: "label-long", name: "unbrokenlabel".repeat(4) })] })
];

export const archivedTasks = [
  task({ id: "task-3", number: 3, key: "API-3", title: "Drop the legacy session cookie", status: "done", archivedAt: daysAgo(2) }),
  task({ id: "task-4", number: 4, key: "API-4", title: "Move health checks to /livez", status: "cancelled", archivedAt: daysAgo(5) })
];

export const trashedTasks = [
  task({ id: "task-7", number: 7, key: "API-7", title: "Prototype a GraphQL gateway", deletedAt: daysAgo(3) }),
  task({ id: "task-8", number: 8, key: "API-8", title: "Spike gRPC health probes", deletedAt: daysAgo(12) })
];

const radarLanes = [
  mainLane({ id: "main-1", repositoryId: "repo-1" }),
  lane({ id: "lane-oauth", repositoryId: "repo-1", name: "OAuth refresh", branch: "lf/oauth-refresh" }),
  lane({ id: "lane-retry", repositoryId: "repo-1", name: "Retry headers", branch: "lf/retry-headers" }),
  lane({ id: "lane-metrics", repositoryId: "repo-1", name: "Metrics export", branch: "lf/metrics-export" })
];

const baseScenario: Scenario = { tasks: loaded(storyTasks), repositories: [api, web] };

export function page(items: TaskContract[]) {
  return async () => ({ items, nextCursor: null });
}

function buildClient(scenario: Scenario): ApiClient {
  const tasks = Object.values(scenario.tasks.byId ?? {});
  const methods: Record<string, unknown> = {
    getTasks: () =>
      scenario.tasks.loading
        ? new Promise(() => undefined)
        : scenario.tasks.error
          ? Promise.reject(new ApiError(503, scenario.tasks.error, "", null, {}))
          : Promise.resolve(tasks),
    getTask: (id: string) => scenario.getTask?.(id) ?? Promise.reject(new ApiError(404, "Not found", "", null, {})),
    getRepositoryLabels: async () => scenario.labels ?? [taskLabel(), taskLabel({ id: "label-auth", name: "auth", color: "#9b7be0" })],
    getIssueRepositories: async () => (scenario.issueRepositoriesFail ? Promise.reject(new ApiError(503, "Unavailable", "", null, {})) : ["repo-1"]),
    getRepositoryIssues: async () => [gitHubIssue(), gitHubIssue({ number: 131, nodeId: "I_131", title: "Fix OAuth token refresh", imported: true })],
    getArchivedTasks: page(scenario.archived ?? []),
    getTrashedTasks: page(scenario.trashed ?? []),
    getPendingInputs: async () => [],
    getRepositoryBranches: async () => ({ repositoryId: "repo-1", baseBranch: "main", branches: [{ name: "main", headCommit: "a", isBase: true, isLane: false }] }),
    getAgentModels: async () => ({ agents: agentModels() })
  };
  return new Proxy({} as ApiClient, { get: (_, name: string) => methods[name] ?? (async () => []) });
}

function seed(scenario: Scenario) {
  hostStore.set({ kind: "connected", client: buildClient(scenario), streamConnected: true });
  forgetTaskViews();
  forgetDescriptionDrafts();
  window.location.hash = "";
  agentCatalogStore.set({ ...initialAgentCatalogState, loaded: true, catalog: agentCatalog({ agents: [catalogAgent(), codexAgent()] }) });
  agentModelsStore.set({ agents: agentModels(), loading: false, refreshing: false });
  repositoriesStore.set(scenario.repositories);
  settingsStore.set(settings());
  radarStore.set({ "repo-1": snapshot({ repositoryId: "repo-1", lanes: radarLanes }) });
  labelsStore.set({});
  issueRepositoriesStore.set(null);
  tasksStore.set({ ...initialTasksState, ...scenario.tasks });
}

function reset() {
  hostStore.set({ kind: "starting" });
  agentCatalogStore.set(initialAgentCatalogState);
  repositoriesStore.set([]);
  radarStore.set({});
  tasksStore.set(initialTasksState);
  forgetTaskViews();
  forgetDescriptionDrafts();
  window.location.hash = "";
}

function Seeded({ scenario }: { scenario: Scenario }) {
  useState(() => seed(scenario));
  useEffect(() => reset, []);
  return (
    <div className="flex h-[760px] flex-col" style={scenario.width ? { width: scenario.width } : undefined}>
      {scenario.repositoryTab ? <RepositoryTasksTab repositoryId={scenario.repositoryTab} /> : <TasksPage taskId={scenario.taskId ?? null} removed={scenario.removed ?? null} />}
    </div>
  );
}

export function renderScenario(overrides: Partial<Scenario>) {
  return <Seeded scenario={{ ...baseScenario, ...overrides }} />;
}

export const cancelledTask = task({ id: "task-30", number: 30, key: "API-30", title: "Drop the XML export", status: "cancelled", rank: "z" });

export function fade(canvasElement: HTMLElement, side: "before" | "after"): HTMLElement {
  const element = canvasElement.querySelector<HTMLElement>(`[data-board-fade=${side}]`);
  if (!element) {
    throw new Error(`The ${side} board fade is missing`);
  }
  return element;
}

export const pickerLabels = [
  taskLabel(),
  taskLabel({ id: "label-auth", name: "auth", color: "#9b7be0" }),
  taskLabel({ id: "label-ui", name: "ui", color: "#3fa37a" }),
  taskLabel({ id: "label-docs", name: "docs", color: "#b8a03a" })
];

export async function openDetailLabels(canvasElement: HTMLElement) {
  const canvas = within(canvasElement);
  const page = within(canvasElement.ownerDocument.body);
  await userEvent.click(await canvas.findByRole("button", { name: /^Labels:/ }));
  const dialog = await page.findByRole("dialog", { name: /^Labels for/ });
  await waitFor(() => expect(dialog).toBeVisible());
  return within(dialog);
}

export async function openCardMenu(canvasElement: HTMLElement) {
  const canvas = within(canvasElement);
  const card = await canvas.findByRole("listitem", { name: /^API-12 / });
  await userEvent.click(within(card).getByRole("button", { name: "More actions for API-12" }));
  return within(await within(canvasElement.ownerDocument.body).findByRole("menu"));
}

export function sameLine(a: HTMLElement, b: HTMLElement): boolean {
  return Math.abs(a.getBoundingClientRect().top - b.getBoundingClientRect().top) < 8;
}

export async function startEditing(canvasElement: HTMLElement) {
  const canvas = within(canvasElement);
  await userEvent.click(await canvas.findByRole("button", { name: "Edit description" }));
  return canvas.getByRole("textbox", { name: "Description" });
}

export const labelsMatchVisibleText = { a11y: { config: { rules: [{ id: "label-content-name-mismatch", enabled: true }] } } };
