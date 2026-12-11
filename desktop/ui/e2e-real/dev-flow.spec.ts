import { existsSync, readFileSync, readdirSync, writeFileSync, mkdirSync } from "node:fs";
import path from "node:path";
import type { Page } from "@playwright/test";
import { test, expect } from "./support/fixtures";
import { queryRows } from "./support/database";
import { branches, git, worktreePaths } from "./support/git";
import { fakeTool } from "./support/paths";

interface SessionRow {
  id: string;
  kind: string;
  vendor: string;
  lane_id: string | null;
  status: string;
  total_cost_usd: number;
  archived_at: string | null;
}

interface LaneRow {
  id: string;
  branch: string;
  worktree_path: string;
}

const docsTask = "EDIT README.md Document the install steps";
const badgesTask = "EDIT README.md Add build status badges";
const docsLane = "install-docs";
const badgesLane = "readme-badges";
const codexTask = "Collect notes on the build";
const codexLane = "codex-notes";
const codexThreadId = "0b7e9a52-4c1d-4f3e-9a8b-6d5c4b3a2f10";

test.describe.configure({ mode: "serial" });

let docsAgentUrl = "";
let badgesAgentUrl = "";
let codexAgentUrl = "";

const laneUrl = /#\/repositories\/[^/]+\/lanes\/[^?]+$/;

function laneButton(app: Page, name: string) {
  return app.getByRole("navigation", { name: "Repositories" }).getByRole("button", { name: new RegExp(`^${name}`) }).first();
}

async function openPage(app: Page, name: string): Promise<void> {
  const rail = app.getByRole("navigation", { name: "Main" });
  await rail.getByRole("button", { name: new RegExp(`^${name}( \\d+ waiting)?$`) }).click();
}

test("first launch shows an empty cockpit", async ({ app }) => {
  await app.goto("/");
  await expect(app.getByText("No active lanes")).toBeVisible();
});

test("settings: register a repository and point Laneforge at the agent CLIs", async ({ app, laneforge }) => {
  await openPage(app, "Settings");
  await expect(app.getByRole("heading", { name: "Settings", level: 2 })).toBeVisible();

  app.once("dialog", (dialog) => dialog.accept(laneforge.sandbox.repository));
  await app.getByRole("button", { name: "Add repository" }).first().click();
  await expect(app.getByText("Repository added")).toBeVisible();
  await expect(app).toHaveURL(/#\/repositories\/[0-9a-f-]+$/);
  await expect(app.getByText(laneforge.sandbox.repository)).toBeVisible();
  await openPage(app, "Settings");

  const repositories = queryRows<{ path: string; base_branch: string }>(
    laneforge.sandbox.databasePath,
    "select path, base_branch from repositories"
  );
  expect(repositories).toEqual([{ path: laneforge.sandbox.repository, base_branch: "main" }]);

  await app.getByRole("navigation", { name: "Settings sections" }).getByRole("button", { name: "Tools" }).click();
  await expect(app.getByText("Not found. Install claude or choose its path.")).toBeVisible();

  const claude = app.getByLabel("Claude Code executable");
  await claude.fill(fakeTool("claude"));
  await claude.press("Enter");
  await expect(app.getByText("Settings saved").first()).toBeVisible();

  const codex = app.getByLabel("Codex executable");
  await codex.fill(fakeTool("codex"));
  await codex.press("Enter");
  await expect(app.getByText("Claude Code 2.1.0 · Codex 0.171.0")).toBeVisible();
  await expect(app.getByText("Ready", { exact: true })).toBeVisible();

  const settings = queryRows<{ key: string; value: string }>(laneforge.sandbox.databasePath, "select key, value from settings");
  const stored = JSON.stringify(settings).replace(/\\+/g, "\\");
  expect(stored).toContain(fakeTool("claude"));
  expect(stored).toContain(fakeTool("codex"));

  await app.getByRole("navigation", { name: "Settings sections" }).getByRole("button", { name: "Plugins" }).click();
  await expect(app.getByText(/^(CLI not found|Not installed)$/)).toHaveCount(2);
  await app.getByRole("button", { name: "Recheck" }).click();
  await expect(app.getByText("Installed", { exact: true })).toHaveCount(2);
  await expect(app.getByText(/plugin needs attention/)).toHaveCount(0);
});

test("scan the sandbox folder for repositories without adding any", async ({ app, laneforge }) => {
  const root = path.dirname(laneforge.sandbox.repository);
  const scratch = path.join(root, "projects", "scratch");
  const hidden = path.join(root, "node_modules", "dependency");
  mkdirSync(scratch, { recursive: true });
  mkdirSync(hidden, { recursive: true });
  git(scratch, "init", "--quiet", "--initial-branch", "main");
  git(hidden, "init", "--quiet", "--initial-branch", "main");
  await openPage(app, "Settings");
  await app.getByRole("navigation", { name: "Settings sections" }).getByRole("button", { name: "Workspace" }).click();

  app.once("dialog", (dialog) => dialog.accept(root));
  await app.getByRole("button", { name: "Scan a folder…" }).first().click();

  const dialog = app.getByRole("dialog", { name: "Scan a folder for repositories" });
  const list = dialog.getByRole("region", { name: `Repositories in ${path.basename(root)}` });
  await expect(list.getByRole("listitem")).toHaveCount(2);
  await expect(list.getByRole("checkbox", { name: "Select demo-app" })).toBeChecked();
  await expect(list.getByRole("checkbox", { name: "Select demo-app" })).toBeDisabled();
  await expect(list.getByRole("checkbox", { name: "Select scratch" })).toBeDisabled();
  await expect(list.getByText("No commits", { exact: true })).toBeVisible();
  await expect(dialog.getByText("2 repositories · 1 already added")).toBeVisible();
  await expect(dialog.getByRole("button", { name: "Add repositories" })).toBeDisabled();
  await dialog.getByRole("button", { name: "Cancel" }).click();
  await expect(dialog).toBeHidden();

  const repositories = queryRows<{ path: string }>(laneforge.sandbox.databasePath, "select path from repositories");
  expect(repositories).toEqual([{ path: laneforge.sandbox.repository }]);
});

test("create an empty lane, then start a Claude Code agent in it", async ({ app, laneforge }) => {
  const { repository, databasePath } = laneforge.sandbox;
  await openPage(app, "Repositories");
  await app.getByRole("navigation", { name: "Repositories" }).getByRole("button", { name: "New lane…" }).first().click();
  const dialog = app.getByRole("dialog", { name: "New lane" });
  await dialog.getByLabel("Lane name").fill("Bad Name");
  await expect(dialog.getByRole("alert")).toContainText("Use lowercase letters");
  await dialog.getByLabel("Lane name").fill(docsLane);
  await dialog.getByRole("button", { name: "Create lane" }).click();

  await expect(app.getByText(`Created lane ${docsLane}`)).toBeVisible();
  await expect(app.getByRole("heading", { name: `lf/${docsLane}` })).toBeVisible();
  await expect(app).toHaveURL(laneUrl);
  await expect(app.getByRole("heading", { name: "No agent in this lane yet" })).toBeVisible();
  await expect(laneButton(app, `lf/${docsLane}`)).toBeVisible();
  expect(branches(repository)).toContain(`lf/${docsLane}`);
  const worktreesAfterCreate = worktreePaths(repository);
  expect(worktreesAfterCreate).toHaveLength(2);
  expect(queryRows<SessionRow>(databasePath, "select * from agent_sessions")).toHaveLength(0);

  await app.getByLabel("Start an agent in this lane").fill(docsTask);
  await app.getByRole("button", { name: "Start agent" }).click();
  await expect(app).toHaveURL(laneUrl);
  docsAgentUrl = app.url();

  const conversation = app.getByRole("list", { name: "Conversation" });
  await expect(conversation.getByText("Edited README.md and committed: Document the install steps")).toBeVisible();
  await expect(conversation.getByRole("group", { name: /^Diff of .*README\.md$/ })).toContainText("+Document the install steps");
  await expect(conversation.getByRole("button", { name: /^Bash git commit -am/ })).toBeVisible();

  expect(branches(repository)).toContain(`lf/${docsLane}`);
  const lane = queryRows<LaneRow>(databasePath, "select id, branch, worktree_path from lanes where branch = ?", `lf/${docsLane}`);
  expect(lane).toHaveLength(1);
  expect(worktreePaths(repository)).toEqual(worktreesAfterCreate);
  expect(worktreePaths(repository)).toContain(lane[0].worktree_path);
  expect(readFileSync(path.join(lane[0].worktree_path, "README.md"), "utf8")).toContain("Document the install steps");
  expect(git(lane[0].worktree_path, "log", "-1", "--format=%s")).toBe("Document the install steps");
  expect(readFileSync(path.join(repository, "README.md"), "utf8")).not.toContain("Document the install steps");

  const sessions = queryRows<SessionRow>(databasePath, "select * from agent_sessions where lane_id = ?", lane[0].id);
  expect(sessions).toHaveLength(1);
  expect(sessions[0]).toMatchObject({ kind: "managed", vendor: "claude-code" });

  await expect(laneButton(app, `lf/${docsLane}`)).toHaveAttribute("aria-current", "page");
  await expect(app.getByRole("navigation", { name: "Main" }).getByRole("button", { name: "Sessions" })).toHaveCount(0);

  await openPage(app, "Cockpit");
  await expect(app.locator("[data-lane-card]")).toHaveCount(1);

  await openPage(app, "Repositories");
  await expect(laneButton(app, `lf/${docsLane}`)).toBeVisible();
});

test("chat: a follow-up prompt streams the agent's reply", async ({ app }) => {
  await app.goto(docsAgentUrl);
  const input = app.getByLabel("Message the agent");
  await input.fill("Summarize the change");
  await input.press("Enter");
  const conversation = app.getByRole("list", { name: "Conversation" });
  await expect(conversation.getByText("Summarize the change", { exact: true })).toBeVisible();
  await expect(conversation.getByText("Reading the lane for: Summarize the change")).toBeVisible();
  await expect(conversation.getByText("Done thinking about: Summarize the change")).toBeVisible();
});

test("attachments: a screenshot goes to the agent as an image and a file by path", async ({ app, laneforge }) => {
  await app.goto(docsAgentUrl);
  const png = Buffer.from(
    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8DwHwAFBQIAX8jx0gAAAABJRU5ErkJggg==",
    "base64"
  );
  await app.locator('input[type="file"]').setInputFiles([
    { name: "shot.png", mimeType: "image/png", buffer: png },
    { name: "notes.txt", mimeType: "text/plain", buffer: Buffer.from("remember the badges") }
  ]);
  const tray = app.getByRole("list", { name: "Attachments" });
  await expect(tray.getByText("notes.txt")).toBeVisible();
  await expect(app.getByRole("button", { name: /Send/ })).toBeEnabled();
  const input = app.getByLabel("Message the agent");
  await input.fill("Check the screenshot");
  await input.press("Enter");

  const conversation = app.getByRole("list", { name: "Conversation" });
  await expect(conversation.getByText("I can see 1 image(s).")).toBeVisible();
  await expect(conversation.getByText("Reading the lane for: Check the screenshot")).toBeVisible();
  await expect(conversation.getByText(/notes\.txt \(text\/plain, 19 bytes\): .*attachments.*notes\.txt/).first()).toBeVisible();
  await expect(conversation.getByRole("img", { name: "shot.png" })).toBeVisible();
  await expect(conversation.getByText("notes.txt", { exact: true })).toBeVisible();
  await expect(tray).toHaveCount(0);

  const attachmentsRoot = path.join(path.dirname(laneforge.sandbox.databasePath), "attachments");
  const stored = readdirSync(attachmentsRoot, { recursive: true }).map(String);
  expect(stored.some((entry) => entry.endsWith("notes.txt"))).toBe(true);
  const lane = queryRows<LaneRow>(laneforge.sandbox.databasePath, "select id, branch, worktree_path from lanes where branch = ?", `lf/${docsLane}`);
  expect(git(lane[0].worktree_path, "status", "--porcelain", "--untracked-files=all")).not.toMatch(/shot\.png|notes\.txt/);
});

test("needs you: allow a command approval once", async ({ app, laneforge }) => {
  await app.goto(docsAgentUrl);
  const input = app.getByLabel("Message the agent");
  await input.fill("ASK pnpm lint");
  await input.press("Enter");

  await openPage(app, "Needs you");
  const requests = app.getByRole("list", { name: `Requests in lf/${docsLane}` });
  await expect(requests.getByText("pnpm lint").first()).toBeVisible();
  await requests.getByRole("button", { name: "Allow once" }).click();
  await expect(requests.getByRole("button", { name: "Allow once" })).toHaveCount(0);
  await expect(app.getByText(new RegExp(`Allowed · .* / lf/${docsLane}`))).toBeVisible();
  await expect(app.getByRole("list", { name: `Responses in lf/${docsLane}` }).getByText("Approved and ran: pnpm lint")).toBeVisible();

  await app.goto(docsAgentUrl);
  await expect(app.getByRole("list", { name: "Conversation" }).getByText("Approved and ran: pnpm lint")).toBeVisible();

  const resolved = queryRows<{ decision: string; tool_name: string }>(
    laneforge.sandbox.databasePath,
    "select decision, tool_name from resolved_pending_inputs where tool_name is not null"
  );
  expect(resolved).toEqual([{ tool_name: "Bash", decision: "Allow" }]);
});

async function setPreferredAgent(app: Page, databasePath: string, vendor: "ClaudeCode" | "Codex"): Promise<void> {
  await openPage(app, "Settings");
  await app.getByRole("navigation", { name: "Settings sections" }).getByRole("button", { name: "Agent defaults" }).click();
  await app.locator("#settings-preferred-agent").selectOption(vendor);
  await expect
    .poll(() => queryRows<{ value: string }>(databasePath, "select value from settings where key = 'agents.preferredVendor'")[0]?.value ?? "")
    .toContain(vendor);
}

test("create an empty lane, then start a Codex agent in it", async ({ app, laneforge }) => {
  const { repository, databasePath } = laneforge.sandbox;
  await setPreferredAgent(app, databasePath, "Codex");

  await openPage(app, "Repositories");
  await app.getByRole("navigation", { name: "Repositories" }).getByRole("button", { name: "New lane…" }).first().click();
  const dialog = app.getByRole("dialog", { name: "New lane" });
  await dialog.getByLabel("Lane name").fill(codexLane);
  await dialog.getByRole("button", { name: "Create lane" }).click();
  await expect(app.getByText(`Created lane ${codexLane}`)).toBeVisible();
  await expect(app.getByRole("heading", { name: "No agent in this lane yet" })).toBeVisible();
  const worktreesAfterCreate = worktreePaths(repository);

  await app.getByLabel("Start an agent in this lane").fill(codexTask);
  await app.getByRole("button", { name: "Start agent" }).click();
  await expect(app).toHaveURL(laneUrl);
  codexAgentUrl = app.url();
  await expect(app.getByRole("list", { name: "Conversation" }).getByText(`Looked into: ${codexTask}`)).toBeVisible();

  const lane = queryRows<LaneRow>(databasePath, "select id, branch, worktree_path from lanes where branch = ?", `lf/${codexLane}`);
  expect(lane).toHaveLength(1);
  expect(worktreePaths(repository)).toEqual(worktreesAfterCreate);
  const sessions = queryRows<SessionRow>(databasePath, "select * from agent_sessions where lane_id = ?", lane[0].id);
  expect(sessions).toHaveLength(1);
  expect(sessions[0]).toMatchObject({ kind: "managed", vendor: "codex" });

  await setPreferredAgent(app, databasePath, "ClaudeCode");
});

test("needs you: allow a Codex command approval once", async ({ app, laneforge }) => {
  await app.goto(codexAgentUrl);
  const input = app.getByLabel("Message the agent");
  await input.fill("ASK pnpm lint");
  await input.press("Enter");

  await openPage(app, "Needs you");
  const requests = app.getByRole("list", { name: `Requests in lf/${codexLane}` });
  await expect(requests.getByText("pnpm lint").first()).toBeVisible();
  await requests.getByRole("button", { name: "Allow once" }).click();
  await expect(requests.getByRole("button", { name: "Allow once" })).toHaveCount(0);
  await expect(app.getByText(new RegExp(`Allowed · .* / lf/${codexLane}`))).toBeVisible();
  await expect(app.getByRole("list", { name: `Responses in lf/${codexLane}` }).getByText("Approved and ran: pnpm lint")).toBeVisible();

  await app.goto(codexAgentUrl);
  await expect(app.getByRole("list", { name: "Conversation" }).getByText("Approved and ran: pnpm lint")).toBeVisible();

  const resolved = queryRows<{ decision: string; tool_name: string }>(
    laneforge.sandbox.databasePath,
    "select decision, tool_name from resolved_pending_inputs where tool_name is not null"
  );
  expect(resolved).toEqual([
    { tool_name: "Bash", decision: "Allow" },
    { tool_name: "Bash", decision: "Allow" }
  ]);
});

test("the agent runs the test suite three times with verbose output", async ({ app }) => {
  await app.goto(docsAgentUrl);
  const input = app.getByLabel("Message the agent");
  await input.fill("VERIFY");
  await input.press("Enter");
  await expect(app.getByRole("list", { name: "Conversation" }).getByText("All 3 test runs passed.")).toBeVisible();
});

test("conflict radar: a parallel Codex lane edits the same file", async ({ app, laneforge }) => {
  await openPage(app, "Cockpit");
  await app.getByRole("button", { name: "New lane…" }).first().click();
  const dialog = app.getByRole("dialog", { name: "New lane" });
  await dialog.getByLabel("First prompt (optional)").fill(badgesTask);
  await dialog.getByLabel("Agent").selectOption("Codex");
  await dialog.getByLabel("Lane name").fill(badgesLane);
  await dialog.getByRole("button", { name: "Create and start agent" }).click();
  await expect(app.getByText(`Agent started in lane ${badgesLane}`)).toBeVisible();
  await expect(app.getByRole("heading", { name: `lf/${badgesLane}` })).toBeVisible();
  await expect(app).toHaveURL(laneUrl);
  badgesAgentUrl = app.url();
  const conversation = app.getByRole("list", { name: "Conversation" });
  await expect(conversation.getByText("Edited README.md and committed: Add build status badges")).toBeVisible();
  await expect(conversation.getByRole("group", { name: /^Diff of .*README\.md$/ })).toContainText("+Add build status badges");
  expect(branches(laneforge.sandbox.repository)).toEqual(expect.arrayContaining([`lf/${docsLane}`, `lf/${badgesLane}`]));

  await openPage(app, "Repositories");
  const conflict = app.locator("details").filter({ hasText: "README.md" }).filter({ hasText: "shared file" }).first();
  await expect(conflict).toBeVisible({ timeout: 30_000 });
  await expect(conflict).toContainText(docsLane);
  await expect(conflict).toContainText(badgesLane);
  await expect(app.getByText("1 high risk")).toBeVisible();
  if ((await conflict.getAttribute("open")) === null) {
    await conflict.locator("summary").click();
  }
  await expect(conflict.getByRole("button", { name: "Open diff" })).toBeVisible();
  await expect(conflict.getByText("README.md", { exact: true })).toBeVisible();
  await conflict.getByRole("button", { name: "Open diff" }).click();
  await expect(app).toHaveURL(/#\/repositories\/[^/]+\/lanes\/[^?]+\?view=diff&path=README\.md$/);
  await expect(app.locator(".monaco-diff-editor").getByText("Document the install steps")).toBeVisible();
});

test("costs and optimization show the lane spend and a verbose-output opportunity", async ({ app, laneforge }) => {
  await openPage(app, "Costs");
  await expect(app.getByRole("region", { name: "Key figures" }).getByRole("group", { name: "Spend" })).toContainText(/\$\d+\.\d\d/);
  await expect(app.getByText("No costs yet.")).toHaveCount(0);
  await expect(app.getByRole("button", { name: new RegExp(`^lf/${docsLane}`) })).toBeVisible();

  await openPage(app, "Optimization");
  const opportunity = app.getByText("Command output is verbose");
  await expect(opportunity).toBeVisible();
  await app.getByRole("button", { name: "Apply" }).first().click();
  await expect(app.getByText("Applied to new agent runs")).toBeVisible();
  const compact = queryRows<{ value: string }>(
    laneforge.sandbox.databasePath,
    "select value from settings where key = 'agents.compactCommandOutput'"
  );
  expect(compact).toEqual([{ value: "true" }]);
});

test("an applied optimization leaves the opportunities list", async ({ app }) => {
  await openPage(app, "Optimization");
  await expect(app.getByText("Command output is verbose")).toHaveCount(0, { timeout: 5_000 });
});

test("limits: both agents report their account usage without a model turn", async ({ app, laneforge }) => {
  await openPage(app, "Limits");
  await expect(app.getByRole("heading", { name: "Limits" })).toBeVisible();

  const claude = app.getByTestId("usage-limits-card-ClaudeCode");
  await claude.getByRole("button", { name: "Refresh Claude Code limits" }).click();
  await expect(claude.getByRole("group", { name: "5-hour window" })).toContainText("25% used");
  await expect(claude.getByRole("group", { name: "Weekly" })).toContainText("60% used");

  const codex = app.getByTestId("usage-limits-card-Codex");
  await codex.getByRole("button", { name: "Refresh Codex limits" }).click();
  await expect(codex.getByRole("group", { name: "Weekly" })).toContainText("95% used");
  await expect(codex.getByRole("group", { name: "Weekly" })).toHaveAttribute("data-severity", "danger");

  const stored = queryRows<{ provider: string }>(laneforge.sandbox.databasePath, "select provider from usage_limit_snapshots order by provider");
  expect(stored).toHaveLength(2);

  await app.goto(docsAgentUrl);
  await expect(app.getByTestId("usage-limits-indicator")).toContainText("25%");
});

test("create a pull request from the lane Git panel against the remote", async ({ app, laneforge }) => {
  await app.goto(docsAgentUrl);
  await app.getByRole("button", { name: "Create pull request", exact: true }).click();
  const dialog = app.getByRole("dialog", { name: "Create pull request" });
  await expect(dialog.getByLabel("Title")).not.toHaveValue("");
  await expect(dialog.getByLabel("Description")).toHaveValue(/- Document the install steps/);
  await dialog.getByLabel("Description").fill("Adds install steps to the README.");
  await dialog.getByRole("button", { name: "Create pull request" }).click();
  await expect(app.getByText("Pull request created")).toBeVisible();
  await expect(app.getByText("https://github.com/laneforge-e2e/demo-app/pull/1")).toBeVisible();
  await app.reload();
  await expect(app.getByRole("button", { name: /^#1 · open/ })).toBeVisible();
  await expect(app.getByRole("button", { name: "Merge pull request" })).toBeVisible();

  const remoteBranches = git(laneforge.sandbox.remote, "branch", "--format=%(refname:short)");
  expect(remoteBranches.split("\n")).toContain(`lf/${docsLane}`);
  expect(git(laneforge.sandbox.remote, "log", "-1", "--format=%s", `lf/${docsLane}`)).toBe("Document the install steps");
  const ghCalls = readFileSync(laneforge.sandbox.ghLog, "utf8");
  expect(ghCalls).toMatch(new RegExp(`pr create .*--base main.*--head lf/${docsLane}`));
});

test("commit uncommitted lane changes and merge the lane locally", async ({ app, laneforge }) => {
  const { repository, databasePath } = laneforge.sandbox;
  const lane = queryRows<LaneRow>(databasePath, "select id, branch, worktree_path from lanes where branch = ?", `lf/${badgesLane}`);
  expect(lane).toHaveLength(1);
  writeFileSync(path.join(lane[0].worktree_path, "CHANGELOG.md"), "# Changelog\n\n- Build status badges\n");

  await app.goto(badgesAgentUrl);
  await expect(app.getByText("1 uncommitted")).toBeVisible({ timeout: 30_000 });
  await app.getByRole("button", { name: "More ways to ship" }).click();
  await app.getByRole("menuitem", { name: "Merge locally into main" }).click();

  const dialog = app.getByRole("dialog", { name: "Merge locally" });
  await expect(dialog.getByRole("checkbox", { name: "Commit CHANGELOG.md" })).toBeChecked();
  await dialog.getByLabel("Commit message").fill("Add a changelog");
  await dialog.getByRole("button", { name: "Commit and merge" }).click();
  await expect(app.getByText(`lf/${badgesLane} merged into main`)).toBeVisible();

  expect(git(lane[0].worktree_path, "status", "--porcelain")).toBe("");
  expect(git(repository, "branch", "--show-current")).toBe("main");
  expect(git(repository, "log", "-1", "--format=%P", "main").split(" ")).toHaveLength(2);
  expect(git(repository, "log", "--format=%s", "main")).toContain("Add a changelog");
  expect(readFileSync(path.join(repository, "CHANGELOG.md"), "utf8")).toContain("Build status badges");
  expect(readFileSync(path.join(repository, "README.md"), "utf8")).toContain("Add build status badges");
});

test("stop the agent and continue it with a new message", async ({ app, laneforge }) => {
  await app.goto(docsAgentUrl);
  await app.getByRole("button", { name: "End session" }).click();
  await expect(app.getByText("Session ended. Send a message to resume it.")).toBeVisible();

  const input = app.getByLabel("Message the agent");
  await input.fill("Pick up where you left off");
  await input.press("Enter");
  await expect(app.getByRole("list", { name: "Conversation" }).getByText("Done thinking about: Pick up where you left off")).toBeVisible();

  const rows = queryRows<SessionRow>(
    laneforge.sandbox.databasePath,
    "select s.* from agent_sessions s join lanes l on l.id = s.lane_id where l.branch = ?",
    `lf/${docsLane}`
  );
  expect(rows).toHaveLength(1);
  expect(rows[0].total_cost_usd).toBeGreaterThan(0);
});

test("agents started in a terminal on the main checkout are imported into the read-only main lane", async ({ app, laneforge }) => {
  const { repository, claudeProjects, codexSessions } = laneforge.sandbox;
  const sessionId = "6f1d2c3b-0a9e-4e7d-8c1b-2a3f4e5d6c7b";
  const folder = path.join(claudeProjects, repository.replace(/[\\/:]/g, "-"));
  mkdirSync(folder, { recursive: true });
  const now = new Date().toISOString();
  const line = (entry: object) => JSON.stringify({ cwd: repository, sessionId, isSidechain: false, timestamp: now, ...entry });
  writeFileSync(
    path.join(folder, `${sessionId}.jsonl`),
    [
      line({ type: "user", uuid: "u1", message: { role: "user", content: "Fix the flaky login test" } }),
      line({ type: "assistant", uuid: "a1", message: { role: "assistant", model: "claude-sonnet-4-5", content: [{ type: "text", text: "Looking at the login test now." }] } })
    ].join("\n") + "\n"
  );
  const rolloutFolder = path.join(codexSessions, "2026", "11", "22");
  mkdirSync(rolloutFolder, { recursive: true });
  const codexMessage = (role: string, text: string) =>
    JSON.stringify({ timestamp: now, type: "response_item", payload: { type: "message", role, content: [{ type: role === "user" ? "input_text" : "output_text", text }] } });
  const rollout = path.join(rolloutFolder, `rollout-2026-11-22T10-00-00-${codexThreadId}.jsonl`);
  writeFileSync(
    rollout,
    [
      JSON.stringify({ timestamp: now, type: "session_meta", payload: { id: codexThreadId, cwd: repository, cli_version: "0.171.0", git: { branch: "main" } } }),
      codexMessage("user", "Speed up the CI cache"),
      codexMessage("assistant", "Checking the CI cache keys."),
      JSON.stringify({ timestamp: now, type: "event_msg", payload: { type: "task_complete", turn_id: "turn-1" } })
    ].join("\n") + "\n"
  );

  const visible = () => queryRows<SessionRow>(laneforge.sandbox.databasePath, "select * from agent_sessions where kind = 'observed' and repository_id is not null");
  await openPage(app, "Repositories");
  await app.getByRole("button", { name: "Import sessions…" }).click();
  const dialog = app.getByRole("dialog", { name: "Import sessions" });
  const candidate = dialog.getByRole("checkbox", { name: /Fix the flaky login test/ });
  const codexCandidate = dialog.getByRole("checkbox", { name: /Speed up the CI cache/ });
  await expect(candidate).toBeVisible({ timeout: 30_000 });
  await expect(codexCandidate).toBeVisible({ timeout: 30_000 });
  await expect(laneButton(app, "main")).toHaveCount(0);
  expect(visible()).toHaveLength(0);

  await candidate.check();
  await codexCandidate.check();
  await dialog.getByRole("button", { name: "Import 2 sessions" }).click();
  await expect(dialog).toHaveCount(0);
  const main = laneButton(app, "main");
  await expect(main).toBeVisible({ timeout: 30_000 });
  await main.click();
  await expect(app).toHaveURL(/#\/repositories\/[^/]+\/lanes\/main$/);
  await expect(app.getByText(/^Run \d · Codex · .* · Speed up the CI cache$/)).toBeVisible();
  await expect(app.getByText(/^Run \d · Claude Code · .* · Fix the flaky login test$/)).toBeVisible();
  await expect(app.getByText("Looking at the login test now.").or(app.getByText("Checking the CI cache keys."))).toHaveCount(1);
  await expect(app.getByText(/^Read only\./)).toBeVisible();
  await expect(app.getByLabel("Message the agent")).toHaveCount(0);


  const rows = queryRows<SessionRow>(laneforge.sandbox.databasePath, "select * from agent_sessions where kind = 'observed' order by vendor");
  expect(rows.map((row) => row.vendor)).toEqual(["claude-code", "codex"]);
});

test("needs you: a finished terminal response stays unread until it is opened", async ({ app, laneforge }) => {
  const { repository, claudeProjects, databasePath } = laneforge.sandbox;
  const sessionId = "6f1d2c3b-0a9e-4e7d-8c1b-2a3f4e5d6c7b";
  const log = path.join(claudeProjects, repository.replace(/[\\/:]/g, "-"), `${sessionId}.jsonl`);
  await openPage(app, "Needs you");

  const finished = JSON.stringify({
    cwd: repository,
    sessionId,
    isSidechain: false,
    timestamp: new Date().toISOString(),
    type: "assistant",
    uuid: "a2",
    message: {
      role: "assistant",
      model: "claude-sonnet-4-5",
      content: [{ type: "text", text: "Fixed the flaky login test." }],
      stop_reason: "end_turn"
    }
  });
  writeFileSync(log, readFileSync(log, "utf8") + finished + "\n");

  const responses = app.getByRole("list", { name: "Responses in main" });
  await expect(responses.getByText("Fixed the flaky login test.")).toBeVisible({ timeout: 30_000 });
  const unread = () => queryRows<{ last_response_sequence: number | null; reviewed_sequence: number | null }>(
    databasePath,
    "select last_response_sequence, reviewed_sequence from agent_sessions where external_session_id = ?",
    sessionId
  )[0];
  expect(unread().reviewed_sequence).toBeNull();

  await responses.getByRole("article").filter({ hasText: "Fixed the flaky login test." })
    .getByRole("link", { name: "Open response" }).click();
  await expect(app).toHaveURL(/[?&]event=\d+$/);
  await expect(app.getByRole("list", { name: "Conversation" }).getByText("Fixed the flaky login test.")).toBeVisible();
  await expect.poll(() => unread().reviewed_sequence).toBe(unread().last_response_sequence);

  await openPage(app, "Needs you");
  await expect(app.getByText("Fixed the flaky login test.")).toHaveCount(0);
});

const takeOverSessionId = "8a2e4b6c-1d3f-4a5b-9c7d-0e1f2a3b4c5d";
const takeOverTitle = "Speed up the startup path";

test("cockpit: take over a terminal session from its card and keep working there", async ({ app, laneforge }) => {
  const { claudeProjects, databasePath } = laneforge.sandbox;
  const [{ worktree_path: worktreePath }] = queryRows<{ worktree_path: string }>(
    databasePath,
    "select worktree_path from lanes where branch = ?",
    `lf/${docsLane}`
  );
  const folder = path.join(claudeProjects, worktreePath.replace(/[\\/:]/g, "-"));
  mkdirSync(folder, { recursive: true });
  writeFileSync(
    path.join(folder, `${takeOverSessionId}.jsonl`),
    JSON.stringify({
      cwd: worktreePath,
      sessionId: takeOverSessionId,
      isSidechain: false,
      timestamp: new Date().toISOString(),
      type: "user",
      uuid: "u1",
      message: { role: "user", content: takeOverTitle }
    }) + "\n"
  );

  await openPage(app, "Repositories");
  await app.getByRole("button", { name: "Import sessions…" }).click();
  const importDialog = app.getByRole("dialog", { name: "Import sessions" });
  await importDialog.getByRole("checkbox", { name: new RegExp(takeOverTitle) }).check();
  await importDialog.getByRole("button", { name: "Import 1 session" }).click();
  await expect(importDialog).toHaveCount(0);

  await openPage(app, "Cockpit");
  const card = app.getByRole("article", { name: `Lane lf/${docsLane}` });
  await expect(card.getByText("View only · not connected")).toBeVisible({ timeout: 30_000 });
  await card.getByRole("button", { name: "Continue in Laneforge" }).click();
  await app.getByRole("alertdialog").getByRole("button", { name: "Take ownership" }).click();

  const composer = card.getByLabel(`Message lf/${docsLane}`);
  await expect(composer).toBeFocused();
  await expect(card.getByText(/View only/)).toHaveCount(0);
  const status = () =>
    queryRows<SessionRow>(databasePath, "select * from agent_sessions where external_session_id = ?", takeOverSessionId)[0];
  expect(status()).toMatchObject({ kind: "managed", status: "resumable" });

  await composer.fill("Profile the startup");
  await composer.press("Enter");
  await expect(card.getByText("Done thinking about: Profile the startup")).toBeVisible({ timeout: 30_000 });
  await expect.poll(() => status().status).toBe("idle");
});

test("restart: a taken-over session is still ready to continue after reopening the app", async ({ app, laneforge }) => {
  await app.goto("about:blank");
  await laneforge.restart();
  await app.goto(laneforge.ui.url);

  const card = app.getByRole("article", { name: `Lane lf/${docsLane}` });
  await expect(card).toBeVisible({ timeout: 30_000 });
  await card.getByRole("button", { name: "Expand to full width" }).click();
  await expect(card.getByText(/^(Ready to continue|Response ready)$/)).toBeVisible();
  const row = queryRows<SessionRow>(laneforge.sandbox.databasePath, "select * from agent_sessions where external_session_id = ?", takeOverSessionId)[0];
  expect(row).toMatchObject({ kind: "managed", status: "resumable" });

  const composer = card.getByLabel(`Message lf/${docsLane}`);
  await composer.fill("Continue after the restart");
  await composer.press("Enter");
  await expect(card.getByText("Done thinking about: Continue after the restart")).toBeVisible({ timeout: 30_000 });
});

test("theme and fonts persist across a reload", async ({ app }) => {
  await openPage(app, "Settings");
  await app.getByRole("navigation", { name: "Settings sections" }).getByRole("button", { name: "Appearance" }).click();
  await app.getByRole("radio", { name: "Dark" }).click();
  await app.locator("#settings-theme").selectOption("nord");
  await app.locator("#settings-ui-font").selectOption("inter");
  await app.locator("#settings-code-font").selectOption("plex-mono");

  await app.reload();
  const root = app.locator("html");
  await expect(root).toHaveAttribute("data-theme", "dark");
  await expect(root).toHaveAttribute("data-palette", "nord");
  await expect(root).toHaveAttribute("data-ui-font", "inter");
  await expect(root).toHaveAttribute("data-code-font", "plex-mono");
});

test("clean up: end the agents, archive their lanes, then delete them and the main chat", async ({ app, laneforge }) => {
  const { repository, databasePath, claudeProjects, codexSessions } = laneforge.sandbox;
  const managedLanes = [`lf/${docsLane}`, `lf/${badgesLane}`, `lf/${codexLane}`];
  const managedSessionCount = queryRows<SessionRow>(databasePath, "select * from agent_sessions where kind = 'managed'").length;
  for (const url of [docsAgentUrl, badgesAgentUrl, codexAgentUrl]) {
    await app.goto(url);
    await app.getByRole("button", { name: "End session" }).click();
    await expect(app.getByText("Session ended. Send a message to resume it.").first()).toBeVisible();
    await expect(app.getByRole("button", { name: "End session" })).toHaveCount(0);
  }

  await openPage(app, "Repositories");
  for (const lane of managedLanes) {
    await laneButton(app, lane).click({ button: "right" });
    await app.getByRole("menuitem", { name: "Archive lane" }).click();
    await expect(app.getByText(`Archived ${lane}`)).toBeVisible();
    await expect(laneButton(app, lane)).toHaveCount(0);
  }

  await expect
    .poll(() => queryRows<SessionRow>(databasePath, "select * from agent_sessions where kind = 'managed' and archived_at is not null").length)
    .toBe(managedSessionCount);
  await app.getByRole("checkbox", { name: "Show archived" }).check();
  for (const lane of managedLanes) {
    await expect(laneButton(app, lane)).toBeVisible();
  }

  const lanes = queryRows<LaneRow>(databasePath, "select id, branch, worktree_path from lanes");
  for (const lane of managedLanes) {
    await laneButton(app, lane).click({ button: "right" });
    await app.getByRole("menuitem", { name: "Delete lane…" }).click();
    const dialog = app.getByRole("alertdialog", { name: `Delete ${lane}?` });
    await expect(dialog.getByRole("checkbox", { name: new RegExp(`Delete the worktree and branch ${lane}`) })).toBeChecked();
    await dialog.getByRole("button", { name: "Delete lane", exact: true }).click();
    await expect(app.getByText(`${lane} deleted`)).toBeVisible({ timeout: 30_000 });
    await expect(laneButton(app, lane)).toHaveCount(0);
  }
  for (const lane of lanes) {
    expect(existsSync(lane.worktree_path)).toBe(false);
  }
  expect(queryRows<SessionRow>(databasePath, "select * from agent_sessions where kind = 'managed'")).toHaveLength(0);

  const mainLog = path.join(claudeProjects, repository.replace(/[\\/:]/g, "-"), "6f1d2c3b-0a9e-4e7d-8c1b-2a3f4e5d6c7b.jsonl");
  const rollout = path.join(codexSessions, "2026", "11", "22", `rollout-2026-11-22T10-00-00-${codexThreadId}.jsonl`);
  expect(existsSync(mainLog)).toBe(true);
  expect(existsSync(rollout)).toBe(true);
  await laneButton(app, "main").click({ button: "right" });
  await app.getByRole("menuitem", { name: "Delete chat…" }).click();
  const chat = app.getByRole("alertdialog", { name: "Delete the chat in main?" });
  await expect(chat.getByText(mainLog)).toBeVisible();
  await expect(chat.getByText(rollout)).toBeVisible();
  await expect(chat.getByText("Nothing in Git changes.")).toBeVisible();
  await chat.getByRole("button", { name: /^Delete chat( when finished)?$/ }).click();
  await expect(laneButton(app, "main")).toHaveCount(0, { timeout: 30_000 });
  await expect.poll(() => existsSync(mainLog)).toBe(false);
  await expect.poll(() => existsSync(rollout)).toBe(false);
  expect(queryRows(databasePath, "select * from deleted_sessions where external_session_id = ?", "6f1d2c3b-0a9e-4e7d-8c1b-2a3f4e5d6c7b")).toHaveLength(1);
  expect(queryRows(databasePath, "select * from deleted_sessions where external_session_id = ?", codexThreadId)).toHaveLength(1);
  expect(queryRows<SessionRow>(databasePath, "select * from agent_sessions")).toHaveLength(0);

  expect(branches(repository)).toEqual(["main"]);
  expect(worktreePaths(repository)).toEqual([repository]);
  expect(git(repository, "status", "--porcelain")).toBe("");
});
