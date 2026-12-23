import { expect, type Locator, type Page } from "@playwright/test";
import { Dialog } from "./dialogs";
import { Shell } from "./shell";

export type SettingsSection = "General" | "Repositories" | "Agent defaults" | "Agents" | "Tools" | "Appearance";

export class SettingsPage {
  readonly shell: Shell;
  readonly root: Locator;
  readonly sections: Locator;
  readonly search: Locator;

  constructor(readonly page: Page) {
    this.shell = new Shell(page);
    this.root = page.getByRole("region", { name: "Settings" });
    this.sections = page.getByRole("navigation", { name: "Settings sections" });
    this.search = page.getByRole("searchbox", { name: "Search settings" }).or(page.getByRole("textbox", { name: "Search settings" })).first();
  }

  async open(section?: SettingsSection): Promise<void> {
    await this.shell.open("Settings");
    await expect(this.root).toBeVisible();
    if (section) {
      await this.section(section);
    }
  }

  async section(name: SettingsSection): Promise<void> {
    await this.sections.getByRole("button", { name, exact: true }).click();
  }

  agentCard(name: "Claude" | "Codex"): AgentCard {
    return new AgentCard(this.page, this.page.getByRole("region", { name: "Agents", exact: true }).getByRole("region", { name, exact: true }), name);
  }

  addRepository(): Locator {
    return this.page.getByRole("button", { name: "Add repository" }).first();
  }

  scanFolder(): Locator {
    return this.page.getByRole("button", { name: "Scan a folder…" }).first();
  }

  themeMode(mode: "Light" | "Dark" | "System"): Locator {
    return this.page.getByRole("radio", { name: mode });
  }

  accentColor(): Locator {
    return this.page.getByRole("button", { name: /^Accent color:/ });
  }
}

export class AgentCard {
  constructor(
    readonly page: Page,
    readonly root: Locator,
    readonly name: string
  ) {}

  async setExecutable(executablePath: string): Promise<void> {
    await this.root.getByRole("button", { name: "Change executable" }).click();
    const dialog = new Dialog(this.page, `${this.name} executable`);
    await dialog.root.getByLabel(`${this.name} path`).fill(executablePath);
    await dialog.button("Use this executable").click();
    await dialog.expectClosed();
  }
}
