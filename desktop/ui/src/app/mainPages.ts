import type { ComponentProps } from "react";
import type { TasksPage as TasksPageComponent } from "../features/tasks/TasksPage";
import { preloadableLazy } from "../lib/preloadableLazy";

export const HomePage = preloadableLazy(() => import("../features/home/HomePage").then((module) => module.HomePage));
export const TasksPage = preloadableLazy<NonNullable<ComponentProps<typeof TasksPageComponent>>>(() => import("../features/tasks/TasksPage").then((module) => module.TasksPage));
export const RepositoriesRoute = preloadableLazy(() => import("./RepositoriesRoute").then((module) => module.RepositoriesRoute));
export const SettingsView = preloadableLazy(() => import("../features/settings/SettingsView").then((module) => module.SettingsView));

const mainPages = [HomePage, TasksPage, RepositoriesRoute, SettingsView];

export function preloadMainPages(): void {
  for (const page of mainPages) {
    void page.preload().catch(() => undefined);
  }
}
