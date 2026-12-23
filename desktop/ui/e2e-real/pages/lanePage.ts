import { expect, type Locator, type Page } from "@playwright/test";
import { ConfirmDialog, CreatePullRequestDialog, MergeLocallyDialog } from "./dialogs";
import { Shell } from "./shell";

export const laneUrl = /#\/repositories\/[^/]+\/lanes\/[^?]+$/;

export class LanePage {
  readonly shell: Shell;
  readonly conversation: Locator;
  readonly composer: Locator;
  readonly startBox: Locator;
  readonly startAgent: Locator;
  readonly agentPicker: Locator;
  readonly taskContext: Locator;
  readonly addTask: Locator;
  readonly permissionMode: Locator;
  readonly attachmentInput: Locator;
  readonly attachments: Locator;
  readonly send: Locator;
  readonly endSession: Locator;
  readonly createPullRequest: Locator;
  readonly moreWaysToShip: Locator;
  readonly moreLaneActions: Locator;
  readonly diffEditor: Locator;
  readonly emptyLane: Locator;
  readonly readOnly: Locator;
  readonly pendingRequests: Locator;
  readonly awaitingApproval: Locator;

  constructor(readonly page: Page) {
    this.shell = new Shell(page);
    this.conversation = page.getByRole("list", { name: "Chat" });
    this.composer = page.getByLabel("Message the agent");
    this.startBox = page.getByLabel("Start an agent in this lane");
    this.startAgent = page.getByRole("button", { name: "Start agent" });
    this.agentPicker = page.getByTestId("agent-model-picker");
    this.taskContext = page.getByRole("list", { name: "Task context" });
    this.addTask = this.taskContext.getByRole("button", { name: "Add task" });
    this.permissionMode = page.getByTestId("permission-mode-chip");
    this.attachmentInput = page.locator('input[type="file"]');
    this.attachments = page.getByRole("list", { name: "Attachments" });
    this.send = page.getByRole("button", { name: /Send/ });
    this.endSession = page.getByRole("button", { name: "End session" });
    this.createPullRequest = page.getByRole("button", { name: "Create pull request", exact: true });
    this.moreWaysToShip = page.getByRole("button", { name: "More merge options" });
    this.moreLaneActions = page.getByRole("button", { name: "More lane actions" });
    this.diffEditor = page.locator(".monaco-diff-editor");
    this.emptyLane = page.getByRole("heading", { name: "No agent in this lane yet" });
    this.readOnly = page.getByText(/^Read-only\./);
    this.pendingRequests = page.getByRole("group", { name: "Pending requests" });
    this.awaitingApproval = this.conversation.getByRole("img", { name: "Waiting for your approval" });
  }

  async goto(repositoryId: string, laneId: string, query = ""): Promise<void> {
    await this.page.goto(`/#/repositories/${repositoryId}/lanes/${laneId}${query}`);
  }

  heading(name: string): Locator {
    return this.page.getByRole("heading", { name, exact: true });
  }

  get title(): Locator {
    return this.page.getByTestId("lane-title");
  }

  get titleInput(): Locator {
    return this.page.getByRole("textbox", { name: "Lane name" });
  }

  get sessionTitle(): Locator {
    return this.title;
  }

  get operationChip(): Locator {
    return this.page.locator("[data-git-operation]");
  }

  async allowOnce(): Promise<void> {
    await this.pendingRequests.getByRole("button", { name: /^Allow once/ }).click();
    await expect(this.pendingRequests).toHaveCount(0);
  }

  get branch(): Locator {
    return this.page.getByTestId("lane-branch");
  }

  async renameInline(name: string): Promise<void> {
    await this.title.dblclick();
    await this.titleInput.fill(name);
    await this.titleInput.press("Enter");
    await expect(this.titleInput).toHaveCount(0);
  }

  message(text: string | RegExp): Locator {
    return this.conversation.getByText(text);
  }

  async expectMessage(text: string | RegExp): Promise<void> {
    await expect(this.message(text).first()).toBeVisible();
  }

  async sendMessage(text: string): Promise<void> {
    await this.composer.fill(text);
    await this.composer.press("ControlOrMeta+Enter");
  }

  async startWith(prompt: string): Promise<void> {
    await this.startBox.fill(prompt);
    await this.startAgent.click();
  }

  async endCurrentSession(): Promise<void> {
    await this.endSession.click();
    await new ConfirmDialog(this.page).confirm("End session");
  }

  async openCreatePullRequest(): Promise<CreatePullRequestDialog> {
    await this.createPullRequest.click();
    const dialog = new CreatePullRequestDialog(this.page);
    await dialog.expectOpen();
    return dialog;
  }

  async openMergeLocally(baseBranch = "main"): Promise<MergeLocallyDialog> {
    await this.moreWaysToShip.click();
    await this.page.getByRole("menuitem", { name: `Merge locally into ${baseBranch}` }).click();
    const dialog = new MergeLocallyDialog(this.page);
    await dialog.expectOpen();
    return dialog;
  }

  async expandTools(): Promise<void> {
    const collapsed = this.conversation.locator("button[aria-expanded=false]:has([data-tool-group])");
    while ((await collapsed.count()) > 0) {
      await collapsed.first().click();
    }
  }

  async showDiffOf(file: RegExp): Promise<Locator> {
    await this.expandTools();
    const edits = this.conversation.getByRole("button", { name: /^Edit / }).and(this.conversation.locator("[aria-expanded=false]"));
    while ((await edits.count()) > 0) {
      await edits.first().click();
    }
    return this.conversation.getByRole("group", { name: file });
  }
}
