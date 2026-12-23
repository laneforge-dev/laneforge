import { expect, type Locator, type Page } from "@playwright/test";

export class CommandPalette {
  readonly root: Locator;
  readonly input: Locator;

  constructor(readonly page: Page) {
    this.root = page.getByRole("dialog", { name: "Command launcher" });
    this.input = this.root.getByRole("combobox");
  }

  async open(): Promise<void> {
    await this.page.keyboard.press("ControlOrMeta+k");
    await expect(this.root).toBeVisible();
  }

  command(name: string | RegExp): Locator {
    return this.root.getByRole("option", { name });
  }

  async run(name: string | RegExp, query?: string): Promise<void> {
    if (query !== undefined) {
      await this.input.fill(query);
    }
    await this.command(name).click();
  }

  async close(): Promise<void> {
    await this.page.keyboard.press("Escape");
    await expect(this.root).toBeHidden();
  }
}
