import type { Page } from "@playwright/test";
import { CommandPalette } from "./commandPalette";
import { HomePage } from "./homePage";
import { LanePage } from "./lanePage";
import { LimitsPanel } from "./limitsPanel";
import { RepositoriesPage } from "./repositoriesPage";
import { SettingsPage } from "./settingsPage";
import { Shell } from "./shell";
import { TasksPage } from "./tasksPage";

export * from "./commandPalette";
export * from "./dialogs";
export * from "./homePage";
export * from "./lanePage";
export * from "./limitsPanel";
export * from "./repositoriesPage";
export * from "./settingsPage";
export * from "./shell";
export * from "./tasksPage";

export function pagesFor(page: Page) {
  return {
    shell: new Shell(page),
    home: new HomePage(page),
    tasks: new TasksPage(page),
    repositories: new RepositoriesPage(page),
    lane: new LanePage(page),
    settings: new SettingsPage(page),
    limits: new LimitsPanel(page),
    palette: new CommandPalette(page)
  };
}

export type Pages = ReturnType<typeof pagesFor>;
