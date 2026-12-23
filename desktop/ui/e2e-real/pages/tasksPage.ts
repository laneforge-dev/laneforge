import { expect, type Locator, type Page } from "@playwright/test";
import { NewTaskDialog } from "./dialogs";
import { escapeRegExp, Shell } from "./shell";

export class TasksPage {
  readonly shell: Shell;
  readonly newTask: Locator;
  readonly importIssues: Locator;
  readonly boardView: Locator;
  readonly listView: Locator;
  readonly search: Locator;
  readonly needsYou: Locator;
  readonly archive: Locator;
  readonly trash: Locator;
  readonly emptyState: Locator;

  constructor(readonly page: Page) {
    this.shell = new Shell(page);
    this.newTask = page.getByRole("button", { name: "New task", exact: true });
    this.importIssues = page.getByRole("button", { name: "Import from GitHub" });
    this.boardView = page.getByRole("radio", { name: "Board" });
    this.listView = page.getByRole("radio", { name: "List" });
    this.search = page.getByRole("textbox", { name: "Search tasks" });
    this.needsYou = page.getByRole("button", { name: "Needs you" });
    this.archive = page.getByRole("button", { name: "Archive", exact: true });
    this.trash = page.getByRole("button", { name: "Trash", exact: true });
    this.emptyState = page.getByText(/^(No tasks yet|No repositories yet)$/);
  }

  async open(): Promise<void> {
    await this.shell.open("Tasks");
  }

  async gotoTask(taskId: string): Promise<TaskDetailPage> {
    await this.page.goto(`/#/tasks/${taskId}`);
    return new TaskDetailPage(this.page);
  }

  card(title: string): Locator {
    return this.page.getByRole("button", { name: new RegExp(escapeRegExp(title)) }).first();
  }

  async openNewTaskDialog(): Promise<NewTaskDialog> {
    await this.newTask.click();
    const dialog = new NewTaskDialog(this.page);
    await dialog.expectOpen();
    return dialog;
  }

  async taskMenu(title: string): Promise<Locator> {
    await this.card(title).click({ button: "right" });
    return this.page.getByRole("menu");
  }
}

export class TaskDetailPage {
  readonly header: Locator;
  readonly back: Locator;
  readonly startLane: Locator;
  readonly moreActions: Locator;
  readonly copyTask: Locator;
  readonly editDescription: Locator;

  constructor(readonly page: Page) {
    this.header = page.locator("[data-slot=topbar]");
    this.back = page.getByRole("button", { name: "Back to tasks", exact: true });
    this.startLane = page.getByRole("button", { name: "Start lane…" });
    this.moreActions = page.getByRole("button", { name: "More actions" });
    this.copyTask = page.getByRole("button", { name: "Copy key and title" });
    this.editDescription = page.getByRole("button", { name: "Edit description" });
  }

  async expectKey(key: string): Promise<void> {
    await expect(this.header.getByRole("heading", { name: key })).toBeVisible();
  }
}

export class RemovedTasksPage {
  readonly back: Locator;
  readonly emptyTrash: Locator;

  constructor(readonly page: Page) {
    this.back = page.getByRole("button", { name: "Back to tasks" });
    this.emptyTrash = page.getByRole("button", { name: "Empty trash" });
  }

  restore(key: string): Locator {
    return this.page.getByRole("button", { name: `Restore ${key}` });
  }
}
