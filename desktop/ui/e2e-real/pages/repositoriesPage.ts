import { expect, type Locator, type Page } from "@playwright/test";
import { ImportSessionsDialog, NewLaneDialog } from "./dialogs";
import { escapeRegExp, Shell } from "./shell";

export class RepositoriesPage {
  readonly shell: Shell;
  readonly tree: Locator;
  readonly newLane: Locator;
  readonly importSessions: Locator;
  readonly filterLanes: Locator;

  constructor(readonly page: Page) {
    this.shell = new Shell(page);
    this.tree = page.getByRole("navigation", { name: "Repositories" });
    this.newLane = this.tree.getByRole("button", { name: /^New lane in / }).first();
    this.importSessions = page.getByRole("button", { name: "Import sessions…" });
    this.filterLanes = page.getByRole("button", { name: "Filter lanes", exact: true });
  }

  async open(): Promise<void> {
    await this.shell.open("Repositories");
    await expect(this.tree).toBeVisible();
  }

  async gotoRepository(repositoryId: string, tab?: "lanes" | "overlap" | "tasks" | "usage" | "settings"): Promise<void> {
    await this.page.goto(`/#/repositories/${repositoryId}${tab ? `/${tab}` : ""}`);
  }

  repositoryGroup(name: string): Locator {
    return this.tree.getByRole("group", { name: new RegExp(escapeRegExp(name)) });
  }

  laneButton(name: string, repository?: string): Locator {
    const scope = repository ? this.repositoryGroup(repository) : this.tree;
    return scope.getByRole("button", { name: new RegExp(`^${escapeRegExp(name)}`) }).first();
  }

  async openNewLaneDialog(): Promise<NewLaneDialog> {
    await this.newLane.click();
    const dialog = new NewLaneDialog(this.page);
    await dialog.expectOpen();
    return dialog;
  }

  async openImportSessions(): Promise<ImportSessionsDialog> {
    await this.importSessions.click();
    const dialog = new ImportSessionsDialog(this.page);
    await dialog.expectOpen();
    return dialog;
  }

  async laneMenu(name: string, repository?: string): Promise<LaneRowMenu> {
    await this.laneButton(name, repository).click({ button: "right" });
    return new LaneRowMenu(this.page);
  }

  async repositoryMenu(name: string): Promise<LaneRowMenu> {
    await this.tree.getByRole("button", { name: new RegExp(`^${escapeRegExp(name)}`) }).first().click({ button: "right" });
    return new LaneRowMenu(this.page);
  }

  async showArchived(): Promise<void> {
    await this.filterLanes.click();
    await this.page.getByRole("menuitemcheckbox", { name: "Show archived" }).click();
    await this.page.keyboard.press("Escape");
  }

  taskPrefixes(): TaskPrefixList {
    return new TaskPrefixList(this.page);
  }

  overlapSummary(): Locator {
    return this.page.locator("[data-overlap-line]").filter({ hasText: /[1-9]\d* lanes overlap in [1-9]\d* files?/ });
  }

  overlapConflict(first: string, second: string): Locator {
    return this.page.getByRole("listitem", { name: `${first} and ${second}` });
  }
}

export class LaneRowMenu {
  readonly root: Locator;

  constructor(readonly page: Page) {
    this.root = page.getByRole("menu");
  }

  item(name: string | RegExp): Locator {
    return this.page.getByRole("menuitem", { name });
  }

  async choose(name: string | RegExp): Promise<void> {
    await this.item(name).click();
  }
}

export class TaskPrefixList {
  readonly root: Locator;
  readonly add: Locator;
  readonly input: Locator;
  readonly cancel: Locator;

  constructor(readonly page: Page) {
    this.root = page.getByRole("region", { name: "Task prefixes" });
    this.add = this.root.getByRole("button", { name: "Add prefix" });
    this.input = this.root.getByRole("textbox", { name: "New task prefix" });
    this.cancel = this.root.getByRole("button", { name: "Cancel" });
  }

  makeDefault(prefix: string): Locator {
    return this.root.getByRole("button", { name: `Make default: ${prefix}` });
  }

  remove(prefix: string): Locator {
    return this.root.getByRole("button", { name: `Remove prefix ${prefix}` });
  }

  async addPrefix(prefix: string): Promise<void> {
    await this.add.click();
    await this.input.fill(prefix);
    await this.input.press("Enter");
    await expect(this.input).toHaveCount(0);
  }

  async discardPrefix(prefix: string, how: "cancel" | "escape"): Promise<void> {
    await this.add.click();
    await this.input.fill(prefix);
    if (how === "cancel") {
      await this.cancel.click();
    } else {
      await this.input.press("Escape");
    }
    await expect(this.input).toHaveCount(0);
  }

  removeDialog(prefix: string): Locator {
    return this.page.getByRole("alertdialog", { name: `Remove prefix ${prefix}?` });
  }
}
