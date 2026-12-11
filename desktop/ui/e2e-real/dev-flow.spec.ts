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

test.describe.configure({ mode: "serial" });

let docsAgentUrl = "";
let badgesAgentUrl = "";

async function openPage(app: Page, name: string): Promise<void> {
  const rail = app.getByRole("navigation", { name: "Main" });
  await rail.getByRole("button", { name: new RegExp(`^${name}( \\d+ waiting)?$`) }).click();
}

test("first launch shows an empty cockpit", async ({ app }) => {
  await app.goto("/");
  await expect(app.getByText("No active sessions")).toBeVisible();
});

test("settings: register a repository and point Laneforge at the agent CLIs", async ({ app, laneforge }) => {
  await openPage(app, "Settings");
  await expect(app.getByRole("heading", { name: "Settings", level: 2 })).toBeVisible();

  app.once("dialog", (dialog) => dialog.accept(laneforge.sandbox.repository));
  await app.getByRole("button", { name: "Add repository" }).first().click();
  await expect(app.getByText("Repository added")).toBeVisible();
  await expect(app.getByText(laneforge.sandbox.repository)).toBeVisible();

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
  await expect(app.getByText("CLI not found")).toHaveCount(2);
  await app.getByRole("button", { name: "Recheck" }).click();
  await expect(app.getByText("Installed", { exact: true })).toHaveCount(2);
  await expect(app.getByText(/plugin needs attention/)).toHaveCount(0);
});

test("start a Claude Code agent in a new lane", async ({ app, laneforge }) => {
  const { repository, databasePath } = laneforge.sandbox;
  await openPage(app, "Cockpit");
  await app.getByRole("button", { name: "New agent" }).first().click();
  const dialog = app.getByRole("dialog", { name: "New agent" });
  await dialog.getByLabel("Task").fill(docsTask);
  await dialog.getByLabel("Agent").selectOption("ClaudeCode");
  await dialog.getByLabel("Lane name").fill(docsLane);
  await expect(dialog.getByLabel("Compact command output")).not.toBeChecked();
  await dialog.getByRole("button", { name: "Start agent" }).click();

  await expect(app.getByText(`Agent started in lane ${docsLane}`)).toBeVisible();
  await expect(app).toHaveURL(/#\/agent\//);
  docsAgentUrl = app.url();

  const conversation = app.getByRole("list", { name: "Conversation" });
  await expect(conversation.getByText("Edited README.md and committed: Document the install steps")).toBeVisible();
  await expect(conversation.getByRole("group", { name: /^Diff of .*README\.md$/ })).toContainText("+Document the install steps");
  await expect(conversation.getByRole("button", { name: /^Bash git commit -am/ })).toBeVisible();

  expect(branches(repository)).toContain(`lf/${docsLane}`);
  const lane = queryRows<LaneRow>(databasePath, "select id, branch, worktree_path from lanes where branch = ?", `lf/${docsLane}`);
  expect(lane).toHaveLength(1);
  expect(worktreePaths(repository)).toContain(lane[0].worktree_path);
  expect(readFileSync(path.join(lane[0].worktree_path, "README.md"), "utf8")).toContain("Document the install steps");
  expect(git(lane[0].worktree_path, "log", "-1", "--format=%s")).toBe("Document the install steps");
  expect(readFileSync(path.join(repository, "README.md"), "utf8")).not.toContain("Document the install steps");

  const sessions = queryRows<SessionRow>(databasePath, "select * from agent_sessions where lane_id = ?", lane[0].id);
  expect(sessions).toHaveLength(1);
  expect(sessions[0]).toMatchObject({ kind: "managed", vendor: "claude-code" });

  const rail = app.getByRole("navigation", { name: "Main" });
  await expect(rail.getByRole("button", { name: /install steps/i })).toBeVisible();

  await openPage(app, "Cockpit");
  await expect(app.locator("[data-session-card]")).toHaveCount(1);

  await openPage(app, "Agents");
  await expect(app.getByText(`lf/${docsLane}`)).toBeVisible();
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
  const requests = app.getByLabel("Pending requests");
  await expect(requests.getByText("pnpm lint").first()).toBeVisible();
  await requests.getByRole("button", { name: "Allow once" }).click();
  await expect(requests.getByRole("button", { name: "Allow once" })).toHaveCount(0);
  await expect(app.getByText(/Allowed · .*install steps/)).toBeVisible();
  await expect(app.getByLabel("Unread responses").getByText("Approved and ran: pnpm lint")).toBeVisible();

  await app.goto(docsAgentUrl);
  await expect(app.getByRole("list", { name: "Conversation" }).getByText("Approved and ran: pnpm lint")).toBeVisible();

  const resolved = queryRows<{ decision: string; tool_name: string }>(
    laneforge.sandbox.databasePath,
    "select decision, tool_name from resolved_pending_inputs where tool_name is not null"
  );
  expect(resolved).toEqual([{ tool_name: "Bash", decision: "Allow" }]);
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
  await app.getByRole("button", { name: "New agent" }).first().click();
  const dialog = app.getByRole("dialog", { name: "New agent" });
  await dialog.getByLabel("Task").fill(badgesTask);
  await dialog.getByLabel("Agent").selectOption("Codex");
  await dialog.getByLabel("Lane name").fill(badgesLane);
  await dialog.getByRole("button", { name: "Start agent" }).click();
  await expect(app.getByText(`Agent started in lane ${badgesLane}`)).toBeVisible();
  await expect(app).toHaveURL(/#\/agent\//);
  badgesAgentUrl = app.url();
  const conversation = app.getByRole("list", { name: "Conversation" });
  await expect(conversation.getByText("Edited README.md and committed: Add build status badges")).toBeVisible();
  await expect(conversation.getByRole("group", { name: /^Diff of .*README\.md$/ })).toContainText("+Add build status badges");
  expect(branches(laneforge.sandbox.repository)).toEqual(expect.arrayContaining([`lf/${docsLane}`, `lf/${badgesLane}`]));

  await openPage(app, "Radar");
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
  await expect(app).toHaveURL(/#\/diff\/.*path=README\.md/);
  await expect(app.locator(".monaco-diff-editor").getByText("Document the install steps")).toBeVisible();
});

test("costs and optimization show the session spend and a verbose-output opportunity", async ({ app, laneforge }) => {
  await openPage(app, "Costs");
  await expect(app.getByRole("region", { name: "Key figures" }).getByRole("group", { name: "Spend" })).toContainText(/\$\d+\.\d\d/);
  await expect(app.getByText("No costs yet.")).toHaveCount(0);

  await openPage(app, "Optimization");
  const opportunity = app.getByText("Command output is verbose");
  await expect(opportunity).toBeVisible();
  await app.getByRole("button", { name: "Apply" }).first().click();
  await expect(app.getByText("Applied to new sessions")).toBeVisible();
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

test("create a pull request from the lane against the local remote", async ({ app, laneforge }) => {
  await app.goto(docsAgentUrl);
  await app.getByRole("button", { name: "Create PR…" }).click();
  const dialog = app.getByRole("dialog", { name: "Create pull request" });
  await expect(dialog.getByLabel("Title")).not.toHaveValue("");
  await dialog.getByLabel("Summary").fill("Adds install steps to the README.");
  await dialog.getByRole("button", { name: "Create PR" }).click();
  await expect(app.getByText("Pull request created")).toBeVisible();
  await expect(app.getByText("https://github.com/laneforge-e2e/demo-app/pull/1")).toBeVisible();

  const remoteBranches = git(laneforge.sandbox.remote, "branch", "--format=%(refname:short)");
  expect(remoteBranches.split("\n")).toContain(`lf/${docsLane}`);
  expect(git(laneforge.sandbox.remote, "log", "-1", "--format=%s", `lf/${docsLane}`)).toBe("Document the install steps");
  const ghCalls = readFileSync(laneforge.sandbox.ghLog, "utf8");
  expect(ghCalls).toMatch(new RegExp(`pr create .*--base main.*--head lf/${docsLane}`));
});

test("stop the agent and continue it with a new message", async ({ app, laneforge }) => {
  await app.goto(docsAgentUrl);
  await app.getByRole("button", { name: "End session" }).click();
  await expect(app.getByText("Session ended. Send a message to resume it.")).toBeVisible();

  const input = app.getByLabel("Message the agent");
  await input.fill("Pick up where you left off");
  await input.press("Enter");
  await expect(app.getByRole("list", { name: "Conversation" }).getByText("Done thinking about: Pick up where you left off")).toBeVisible();

  const sessionId = docsAgentUrl.split("#/agent/")[1];
  const rows = queryRows<SessionRow>(laneforge.sandbox.databasePath, "select * from agent_sessions where id = ?", sessionId);
  expect(rows[0].total_cost_usd).toBeGreaterThan(0);
});

test("an agent started in a terminal shows up as an observed, view-only session", async ({ app, laneforge }) => {
  const { repository, claudeProjects } = laneforge.sandbox;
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

  await openPage(app, "Agents");
  await app.getByRole("radio", { name: /^Observed/ }).click();
  const observed = app.getByText("Fix the flaky login test").first();
  await expect(observed).toBeVisible({ timeout: 30_000 });
  await observed.click();
  await expect(app.getByText("Looking at the login test now.")).toBeVisible();
  await expect(app.getByText("Not connected. Laneforge connects when Claude Code next calls the plugin.")).toBeVisible();
  await expect(app.getByText(/plugin needs attention/)).toHaveCount(0);
  await expect(app.getByLabel("Message the agent")).toHaveCount(0);

  const rows = queryRows<SessionRow>(laneforge.sandbox.databasePath, "select * from agent_sessions where kind = 'observed'");
  expect(rows).toHaveLength(1);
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

  const responses = app.getByRole("list", { name: "Unread responses" });
  await expect(responses.getByText("Fixed the flaky login test.")).toBeVisible({ timeout: 30_000 });
  const unread = () => queryRows<{ last_response_sequence: number | null; reviewed_sequence: number | null }>(
    databasePath,
    "select last_response_sequence, reviewed_sequence from agent_sessions where external_session_id = ?",
    sessionId
  )[0];
  expect(unread().reviewed_sequence).toBeNull();

  await responses.getByRole("article").filter({ hasText: "Fixed the flaky login test." })
    .getByRole("link", { name: "Open response" }).click();
  await expect(app).toHaveURL(/\?event=\d+$/);
  await expect(app.getByRole("list", { name: "Conversation" }).getByText("Fixed the flaky login test.")).toBeVisible();
  await expect.poll(() => unread().reviewed_sequence).toBe(unread().last_response_sequence);

  await openPage(app, "Needs you");
  await expect(app.getByText("Fixed the flaky login test.")).toHaveCount(0);
});

const takeOverSessionId = "8a2e4b6c-1d3f-4a5b-9c7d-0e1f2a3b4c5d";
const takeOverTitle = "Speed up the startup path";

test("cockpit: take over a terminal session from its card and keep working there", async ({ app, laneforge }) => {
  const { repository, claudeProjects, databasePath } = laneforge.sandbox;
  const folder = path.join(claudeProjects, repository.replace(/[\\/:]/g, "-"));
  mkdirSync(folder, { recursive: true });
  writeFileSync(
    path.join(folder, `${takeOverSessionId}.jsonl`),
    JSON.stringify({
      cwd: repository,
      sessionId: takeOverSessionId,
      isSidechain: false,
      timestamp: new Date().toISOString(),
      type: "user",
      uuid: "u1",
      message: { role: "user", content: takeOverTitle }
    }) + "\n"
  );

  await openPage(app, "Cockpit");
  const card = app.locator("article[data-session-card]").filter({ has: app.getByRole("heading", { name: takeOverTitle }) });
  await expect(card.getByText("View only · not connected")).toBeVisible({ timeout: 30_000 });
  await card.getByRole("button", { name: "Continue in Laneforge" }).click();
  await app.getByRole("alertdialog").getByRole("button", { name: "Take ownership" }).click();

  const composer = card.getByLabel(`Message ${takeOverTitle}`);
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

  const card = app.locator("article[data-session-card]").filter({ has: app.getByRole("heading", { name: takeOverTitle }) });
  await expect(card).toBeVisible({ timeout: 30_000 });
  await card.getByRole("button", { name: "Expand to full width" }).click();
  await expect(card.getByText(/^(Ready to continue|Response ready)$/)).toBeVisible();
  const row = queryRows<SessionRow>(laneforge.sandbox.databasePath, "select * from agent_sessions where external_session_id = ?", takeOverSessionId)[0];
  expect(row).toMatchObject({ kind: "managed", status: "resumable" });

  const composer = card.getByLabel(`Message ${takeOverTitle}`);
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

test("clean up: end both agents, archive their sessions and remove the lanes", async ({ app, laneforge }) => {
  const { repository, databasePath } = laneforge.sandbox;
  for (const url of [docsAgentUrl, badgesAgentUrl]) {
    await app.goto(url);
    await app.getByRole("button", { name: "End session" }).click();
    await expect(app.getByText("Session ended. Send a message to resume it.").first()).toBeVisible();
    await expect(app.getByRole("button", { name: "End session" })).toHaveCount(0);
  }

  await openPage(app, "Agents");
  await app.getByRole("radio", { name: /^Managed/ }).click();
  for (const title of ["install steps", "build status badges"]) {
    await app.getByRole("button", { name: new RegExp(`More actions for .*${title}`, "i") }).click();
    await app.getByRole("menuitem", { name: "Archive" }).click();
    await expect(app.getByText(new RegExp(`^Archived .*${title}`, "i"))).toBeVisible();
  }

  await expect
    .poll(() => queryRows<SessionRow>(databasePath, "select * from agent_sessions where kind = 'managed' and archived_at is not null").length)
    .toBe(2);
  await app.getByRole("radio", { name: /^Archived/ }).click();
  await expect(app.getByText(`lf/${docsLane}`)).toBeVisible();
  await expect(app.getByText(`lf/${badgesLane}`)).toBeVisible();

  const lanes = queryRows<LaneRow>(databasePath, "select id, branch, worktree_path from lanes");
  for (const lane of lanes) {
    git(repository, "worktree", "remove", "--force", lane.worktree_path);
    git(repository, "branch", "-D", lane.branch);
    expect(existsSync(lane.worktree_path)).toBe(false);
  }
  expect(branches(repository)).toEqual(["main"]);
  expect(worktreePaths(repository)).toEqual([repository]);
  expect(git(repository, "status", "--porcelain")).toBe("");
});
