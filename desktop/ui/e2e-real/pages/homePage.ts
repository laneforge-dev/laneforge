import { expect, type Locator, type Page } from "@playwright/test";
import { escapeRegExp, Shell } from "./shell";

export class HomePage {
  readonly shell: Shell;
  readonly heading: Locator;
  readonly newLane: Locator;
  readonly search: Locator;
  readonly filterQuery: Locator;
  readonly attention: Locator;
  readonly emptyNoRepositories: Locator;
  readonly emptyNoLanes: Locator;

  constructor(readonly page: Page) {
    this.shell = new Shell(page);
    this.heading = page.getByRole("heading", { name: "Home", level: 2 });
    this.newLane = page.getByRole("button", { name: "New lane…", exact: true }).first();
    this.search = page.getByRole("button", { name: "Search or run a command", exact: true });
    this.filterQuery = page.getByRole("textbox", { name: "Filter lanes" });
    this.attention = page.locator("[data-lane-attention]");
    this.emptyNoRepositories = page.getByText("No repositories yet");
    this.emptyNoLanes = page.getByText("No lanes yet");
  }

  async goto(): Promise<void> {
    await this.page.goto("/");
    await expect(this.heading).toBeVisible();
  }

  async open(): Promise<void> {
    await this.shell.railButton("Home").click();
    await expect(this.heading).toBeVisible();
  }

  laneRow(name: string): Locator {
    return this.page.getByRole("button", { name: new RegExp(`^${escapeRegExp(name)} `) });
  }

  laneAttention(name: string): Locator {
    return this.page.locator("[data-lane-row]").filter({ has: this.laneRow(name) }).locator("[data-lane-attention]");
  }

  async toggleStateFilter(state: "Needs you" | "Running" | "Response ready" | "Idle"): Promise<void> {
    await this.page.getByRole("button", { name: /^Filter(,|$)/ }).click();
    await this.page.getByRole("menuitem", { name: "Status" }).click();
    await this.page.getByRole("menuitemcheckbox", { name: new RegExp(`^${state}`) }).click();
    await this.page.keyboard.press("Escape");
    await this.page.keyboard.press("Escape");
  }

  async selectLaneByAttention(name: string): Promise<LanePanel> {
    await this.laneAttention(name).click();
    const panel = new LanePanel(this.page, name);
    await expect(panel.root).toBeVisible();
    return panel;
  }

  async selectLane(name: string): Promise<LanePanel> {
    await this.laneRow(name).click();
    const panel = new LanePanel(this.page, name);
    await expect(panel.root).toBeVisible();
    return panel;
  }
}

export class LanePanel {
  readonly root: Locator;
  readonly requests: Locator;
  readonly conversation: Locator;
  readonly composer: Locator;
  readonly openLane: Locator;
  readonly openDiff: Locator;
  readonly openResponse: Locator;
  readonly continueInLaneforge: Locator;

  constructor(
    readonly page: Page,
    readonly name: string
  ) {
    this.root = page.getByRole("complementary", { name: `Lane ${name}` });
    this.requests = this.root.getByRole("list", { name: "Requests" });
    this.conversation = this.root.getByRole("log", { name: "Chat" });
    this.composer = this.root.getByLabel(`Message ${name}`);
    this.openLane = this.root.getByRole("button", { name: "Open lane" });
    this.openDiff = this.root.getByRole("button", { name: "Open diff" });
    this.openResponse = this.root.getByRole("button", { name: "Open response" });
    this.continueInLaneforge = this.root.getByRole("button", { name: "Continue in Laneforge" });
  }

  async allowOnce(): Promise<void> {
    await this.requests.getByRole("button", { name: /^Allow once/ }).click();
    await expect(this.requests).toHaveCount(0);
  }

  async send(text: string): Promise<void> {
    await this.composer.fill(text);
    await this.composer.press("ControlOrMeta+Enter");
  }
}
