import { expect, type Locator, type Page } from "@playwright/test";

export class LimitsPanel {
  readonly meter: Locator;
  readonly root: Locator;

  constructor(readonly page: Page) {
    this.meter = page.getByRole("navigation", { name: "Main" }).getByTestId("rail-limits");
    this.root = page.getByRole("dialog", { name: "Limits" });
  }

  async open(): Promise<void> {
    await this.meter.click();
    await expect(this.root).toBeVisible();
  }

  async close(): Promise<void> {
    await this.page.keyboard.press("Escape");
    await expect(this.root).toBeHidden();
    await expect(this.meter).toBeFocused();
  }

  agent(name: string): Locator {
    return this.root.getByRole("region", { name, exact: true });
  }

  window(agent: string, label: string): Locator {
    return this.agent(agent).getByRole("group", { name: label, exact: true });
  }

  refreshButton(agent: string): Locator {
    return this.agent(agent).getByRole("button", { name: `Refresh ${agent} limits`, exact: true });
  }

  async refresh(agent: string): Promise<void> {
    const refreshed = this.page.waitForResponse((response) => new URL(response.url()).pathname === "/api/usage-limits/refresh" && response.ok());
    await this.refreshButton(agent).click();
    await refreshed;
    await expect(this.refreshButton(agent)).not.toHaveAttribute("aria-busy");
  }
}
