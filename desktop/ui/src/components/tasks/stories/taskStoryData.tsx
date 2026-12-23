import { useEffect, useState, type ReactNode } from "react";
import type { ApiClient } from "../../../api/apiClient";
import type { TaskContract } from "../../../api/types/tasks";
import { agentCatalogStore, initialAgentCatalogState } from "../../../domain/agentCatalog/agentCatalogStore";
import { agentModelsStore } from "../../../domain/agentModels/agentModels";
import { closeNewTask } from "../../../domain/tasks/newTask";
import { boardTasks, task } from "../../../domain/tasks/taskFixtures";
import { initialTasksState, tasksStore } from "../../../domain/tasks/taskStore";
import { hostStore, repositoriesStore, settingsStore } from "../../../state/stores";
import { agentCatalog, agentModels, catalogAgent, codexAgent, repository, settings } from "../../../test/fixtures";

export const storyRepository = repository({ id: "repo-1", name: "api-gateway", taskPrefix: "API" });

const storyTasks: TaskContract[] = [
  ...boardTasks(),
  task({ id: "task-14", number: 14, key: "API-14", title: "Surface refresh errors in the client SDK", status: "review", priority: "high", rank: "b" }),
  task({ id: "task-40", number: 40, key: "API-40", title: "Drop the legacy session cookie", status: "done", archivedAt: "2026-12-10T09:00:00Z" })
];

export function storyTask(id: string): TaskContract {
  const found = storyTasks.find((candidate) => candidate.id === id);
  if (!found) {
    throw new Error(`No story task ${id}`);
  }
  return found;
}

export interface TaskStoryScenario {
  tasks?: TaskContract[];
}

function buildClient(tasks: TaskContract[]): ApiClient {
  const methods: Record<string, unknown> = {
    getTasks: async () => tasks,
    getAgentModels: async () => ({ agents: agentModels() }),
    getUsageLimits: async () => ({ agents: [] }),
    getPendingInputs: async () => []
  };
  return new Proxy({} as ApiClient, { get: (_, name: string) => methods[name] ?? (async () => []) });
}

function seed({ tasks = storyTasks }: TaskStoryScenario) {
  hostStore.set({ kind: "connected", client: buildClient(tasks), streamConnected: true });
  repositoriesStore.set([storyRepository]);
  settingsStore.set(settings());
  agentCatalogStore.set({ ...initialAgentCatalogState, loaded: true, catalog: agentCatalog({ agents: [catalogAgent(), codexAgent()] }) });
  agentModelsStore.set({ agents: agentModels(), loading: false, refreshing: false });
  tasksStore.set({ ...initialTasksState, loaded: true, byId: Object.fromEntries(tasks.map((candidate) => [candidate.id, candidate])) });
}

function reset() {
  hostStore.set({ kind: "starting" });
  repositoriesStore.set([]);
  settingsStore.set(null);
  agentCatalogStore.set(initialAgentCatalogState);
  tasksStore.set(initialTasksState);
  closeNewTask();
}

export function SeededTasks({ scenario = {}, children }: { scenario?: TaskStoryScenario; children: ReactNode }) {
  useState(() => seed(scenario));
  useEffect(() => reset, []);
  return children;
}
