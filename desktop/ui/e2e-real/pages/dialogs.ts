import { expect, type Locator, type Page } from "@playwright/test";

export class Dialog {
  readonly root: Locator;

  constructor(
    readonly page: Page,
    name: string | RegExp,
    role: "dialog" | "alertdialog" = "dialog"
  ) {
    this.root = page.getByRole(role, { name });
  }

  button(name: string | RegExp): Locator {
    return this.root.getByRole("button", { name, exact: typeof name === "string" });
  }

  async expectOpen(): Promise<void> {
    await expect(this.root).toBeVisible();
  }

  async expectClosed(): Promise<void> {
    await expect(this.root).toHaveCount(0);
  }

  async cancel(): Promise<void> {
    await this.button("Cancel").click();
    await this.expectClosed();
  }
}

export class ConfirmDialog extends Dialog {
  constructor(page: Page, name?: string | RegExp) {
    super(page, name ?? /.*/, "alertdialog");
  }

  async confirm(label: string | RegExp): Promise<void> {
    await this.button(label).click();
  }
}

export class NewLaneDialog extends Dialog {
  readonly laneName: Locator;
  readonly baseBranch: Locator;
  readonly derivedBranch: Locator;
  readonly editBranch: Locator;
  readonly branch: Locator;
  readonly tasks: Locator;
  readonly addTask: Locator;
  readonly create: Locator;

  constructor(page: Page) {
    super(page, "New lane");
    this.laneName = this.root.getByLabel("Name", { exact: true });
    this.baseBranch = this.root.getByRole("button", { name: /^Base branch:/ });
    this.derivedBranch = this.root.getByTestId("new-lane-derived-branch");
    this.editBranch = this.button("Edit branch");
    this.branch = this.root.getByLabel("Branch", { exact: true });
    this.tasks = this.root.getByTestId("task-chip");
    this.addTask = this.button("Add task");
    this.create = this.button("Create lane");
  }
}

export class StartLaneDialog extends Dialog {
  readonly branch: Locator;
  readonly baseBranch: Locator;
  readonly task: Locator;
  readonly submit: Locator;

  constructor(page: Page, key: string) {
    super(page, "New lane");
    this.branch = this.root.getByRole("textbox", { name: "Branch name" });
    this.baseBranch = this.root.getByRole("button", { name: /^Base branch:/ });
    this.task = this.root.getByTestId("task-chip").filter({ hasText: key });
    this.submit = this.button("Create lane");
  }
}

export class RenameLaneDialog extends Dialog {
  readonly name: Locator;
  readonly submit: Locator;

  constructor(page: Page) {
    super(page, "Rename lane");
    this.name = this.root.getByLabel("Name", { exact: true });
    this.submit = this.button("Rename");
  }

  async rename(name: string): Promise<void> {
    await this.name.fill(name);
    await this.submit.click();
    await this.expectClosed();
  }
}

export class AgentModelPicker {
  readonly root: Locator;
  readonly effort: Locator;

  constructor(readonly page: Page) {
    this.root = page.getByRole("dialog", { name: "Agents and models" });
    this.effort = this.root.getByRole("slider", { name: "Reasoning effort" });
  }

  agent(name: "Claude" | "Codex"): Locator {
    return this.root.getByRole("menuitem", { name });
  }

  async pickModel(agent: "Claude" | "Codex", model: string): Promise<void> {
    await this.agent(agent).click();
    await this.page.getByRole("menu", { name: agent }).getByRole("menuitemradio", { name: model }).click();
    await expect(this.root).toBeHidden();
  }

  async pickFirstModel(agent: "Claude" | "Codex"): Promise<void> {
    await this.agent(agent).click();
    await this.page.getByRole("menu", { name: agent }).getByRole("menuitemradio").first().click();
    await expect(this.root).toBeHidden();
  }

  async setEffort(label: string): Promise<void> {
    await this.effort.focus();
    await this.page.keyboard.press("Home");
    for (let step = 0; step < 4 && (await this.effort.getAttribute("aria-valuetext")) !== label; step += 1) {
      await this.page.keyboard.press("ArrowRight");
    }
    await expect(this.effort).toHaveAttribute("aria-valuetext", label);
  }

  async close(): Promise<void> {
    await this.page.keyboard.press("Escape");
    await expect(this.root).toBeHidden();
  }
}

export class NewTaskDialog extends Dialog {
  readonly title: Locator;
  readonly status: Locator;
  readonly create: Locator;

  constructor(page: Page) {
    super(page, "New task");
    this.title = this.root.getByRole("textbox", { name: "Title" });
    this.status = this.root.getByRole("combobox", { name: "Status" });
    this.create = this.root.getByRole("button", { name: /^Create task/ });
  }
}

export class TaskPickerPopover {
  readonly search: Locator;
  readonly options: Locator;

  constructor(readonly page: Page) {
    this.search = page.getByRole("combobox", { name: "Search tasks" });
    this.options = page.getByRole("listbox", { name: "Tasks" }).getByRole("option");
  }

  option(name: string | RegExp): Locator {
    return this.page.getByRole("option", { name });
  }
}

export class ImportSessionsDialog extends Dialog {
  constructor(page: Page) {
    super(page, "Import sessions");
  }

  candidate(title: string | RegExp): Locator {
    return this.root.getByRole("checkbox", { name: title instanceof RegExp ? title : new RegExp(title) });
  }

  importButton(count: number): Locator {
    return this.button(`Import ${count} session${count === 1 ? "" : "s"}`);
  }
}

export class ScanFolderDialog extends Dialog {
  constructor(page: Page) {
    super(page, "Scan a folder for repositories");
  }

  list(folderName: string): Locator {
    return this.root.getByRole("region", { name: `Repositories in ${folderName}` });
  }
}

export class CreatePullRequestDialog extends Dialog {
  readonly title: Locator;
  readonly description: Locator;
  readonly submit: Locator;

  constructor(page: Page) {
    super(page, "Create pull request");
    this.title = this.root.getByLabel("Title");
    this.description = this.root.getByLabel("Description");
    this.submit = this.button("Create pull request");
  }
}

export class MergeLocallyDialog extends Dialog {
  readonly commitMessage: Locator;
  readonly commitAndMerge: Locator;

  constructor(page: Page) {
    super(page, "Merge locally");
    this.commitMessage = this.root.getByLabel("Commit message");
    this.commitAndMerge = this.button("Commit and merge");
  }

  commitFile(file: string): Locator {
    return this.root.getByRole("checkbox", { name: `Commit ${file}` });
  }
}

export class DeleteLaneDialog extends Dialog {
  readonly deleteWorktree: Locator;
  readonly agentFiles: Locator;
  readonly submit: Locator;

  constructor(page: Page, lane: string) {
    super(page, `Delete ${lane}?`, "alertdialog");
    this.deleteWorktree = this.root.getByRole("checkbox", { name: /Delete the worktree and branch/ });
    this.agentFiles = this.root.getByRole("checkbox", { name: /Also delete \d+ other agent files?/ });
    this.submit = this.button("Delete lane");
  }
}
