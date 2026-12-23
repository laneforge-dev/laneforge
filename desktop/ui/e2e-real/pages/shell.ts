import { expect, type Locator, type Page } from "@playwright/test";

export type MainPage = "Home" | "Tasks" | "Repositories" | "Settings";

export const escapeRegExp = (value: string) => value.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");

export class Shell {
  readonly rail: Locator;
  readonly back: Locator;
  readonly pageSidebarToggle: Locator;
  readonly mainSidebarToggle: Locator;
  readonly themeToggle: Locator;
  readonly toasts: Locator;

  constructor(readonly page: Page) {
    this.rail = page.getByRole("navigation", { name: "Main" });
    this.back = page.getByRole("button", { name: "Back", exact: true });
    this.pageSidebarToggle = page.getByRole("button", { name: /^(Collapse|Expand) page sidebar$/ }).first();
    this.mainSidebarToggle = page.getByRole("button", { name: /^(Collapse|Expand) main sidebar$/ });
    this.themeToggle = page.getByRole("button", { name: /^Use (light|dark) theme$/ });
    this.toasts = page.getByRole("region", { name: /Notifications/ });
  }

  railButton(name: MainPage): Locator {
    return this.rail.getByRole("button", { name: new RegExp(`^${name}( \\d+ needs? you)?$`) });
  }

  async open(name: MainPage): Promise<void> {
    await this.railButton(name).click();
  }

  toast(text: string | RegExp): Locator {
    return this.page.getByText(text);
  }

  async expectToast(text: string | RegExp): Promise<void> {
    await expect(this.toast(text).first()).toBeVisible();
  }

  async enterFolderPath(path: string): Promise<void> {
    await this.page.getByRole("textbox", { name: /^Absolute path of the/ }).fill(path);
    await this.page.getByRole("button", { name: "Continue" }).click();
  }

  async goBack(): Promise<void> {
    await this.back.click();
  }

  async goForward(): Promise<void> {
    await this.page.goForward();
  }

  async pressShortcut(keys: string): Promise<void> {
    await this.page.keyboard.press(keys);
  }
}
