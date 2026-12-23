import { existsSync, readFileSync } from "node:fs";
import path from "node:path";
import { covers } from "./actions/covers";
import { AgentModelPicker, laneUrl, NewLaneDialog, RenameLaneDialog, StartLaneDialog } from "./pages";
import { test, expect } from "./support/fixtures";
import { branches, git, worktreePaths } from "./support/git";
import { rows } from "./support/rows";
import { serverPath } from "./support/sandbox";
import { scenario, scenarioReplies } from "./support/scenarios";

test(
  "create an empty lane, then start a Claude agent in it",
  covers("repositories.tree.newLaneInline", "newLane.nameLane", "newLane.submitCreate", "lane.start.submit"),
  async ({ page, pages, seed, laneforge }) => {
    const repo = await seed.repo({ name: "demo-app" });
    const db = rows(laneforge.sandbox);
    await page.goto("/");
    await pages.repositories.open();
    const dialog = await pages.repositories.openNewLaneDialog();
    await dialog.laneName.fill("Main");
    await expect(dialog.root.getByRole("alert")).toContainText("Use up to 80 characters");
    await dialog.laneName.fill("Install docs");
    await expect(dialog.derivedBranch).toHaveText("lf/install-docs");
    await dialog.create.click();

    await expect(pages.lane.heading("Install docs")).toBeVisible();
    await expect(page).toHaveURL(laneUrl);
    await expect(pages.lane.emptyLane).toBeVisible();
    await expect(pages.repositories.laneButton("Install docs")).toBeVisible();
    expect(branches(repo.path)).toContain("lf/install-docs");
    const worktreesAfterCreate = worktreePaths(repo.path);
    expect(worktreesAfterCreate).toHaveLength(2);
    expect(db.query("select * from agent_sessions")).toHaveLength(0);

    await pages.lane.startWith(scenario.edit("README.md", "Document the install steps"));
    await expect(page).toHaveURL(laneUrl);
    await pages.lane.expectMessage(scenarioReplies.edit("README.md", "Document the install steps"));
    await expect(await pages.lane.showDiffOf(/^Diff of .*README\.md$/)).toContainText("+Document the install steps");
    await expect(pages.lane.conversation.getByRole("button", { name: /^Bash git commit -am/ })).toBeVisible();

    const lane = db.lane("lf/install-docs");
    expect(worktreePaths(repo.path)).toEqual(worktreesAfterCreate);
    expect(worktreePaths(repo.path)).toContain(serverPath(lane.worktree_path));
    expect(readFileSync(path.join(lane.worktree_path, "README.md"), "utf8")).toContain("Document the install steps");
    expect(git(lane.worktree_path, "log", "-1", "--format=%s")).toBe("Document the install steps");
    expect(readFileSync(path.join(repo.path, "README.md"), "utf8")).not.toContain("Document the install steps");
    const sessions = db.sessionsInLane("lf/install-docs");
    expect(sessions).toHaveLength(1);
    expect(sessions[0]).toMatchObject({ kind: "managed", agent_id: "claude-code" });

    await expect(pages.repositories.laneButton("Install docs")).toHaveAttribute("aria-current", "page");
    await expect(pages.shell.rail.getByRole("button", { name: "Sessions" })).toHaveCount(0);
    await pages.home.open();
    await expect(page.locator("[data-lane-row]")).toHaveCount(1);
  }
);

test(
  "start a Codex agent in an empty lane",
  covers("lane.start.pickModel"),
  async ({ page, pages, seed, laneforge }) => {
    const repo = await seed.repo();
    const lane = await seed.lane(repo, { name: "codex-notes" });
    const worktreesBefore = worktreePaths(repo.path);
    await pages.lane.goto(repo.id, lane.id);
    await expect(pages.lane.emptyLane).toBeVisible();

    await pages.lane.startBox.fill("Collect notes on the build");
    await pages.lane.agentPicker.click();
    const picker = new AgentModelPicker(page);
    await picker.pickFirstModel("Codex");
    await pages.lane.startAgent.click();
    await pages.lane.expectMessage(scenarioReplies.codexAnswer("Collect notes on the build"));

    expect(worktreePaths(repo.path)).toEqual(worktreesBefore);
    const sessions = rows(laneforge.sandbox).sessionsInLane(lane.branch);
    expect(sessions).toHaveLength(1);
    expect(sessions[0]).toMatchObject({ kind: "managed", agent_id: "codex" });
  }
);

test(
  "create a lane from home, then start a Codex agent with a chosen model and effort in it",
  covers("home.newLane", "lane.start.pickModel"),
  async ({ page, pages, seed, laneforge }) => {
    await seed.repo();
    await pages.home.goto();
    await pages.home.newLane.click();
    const dialog = new NewLaneDialog(page);
    await expect(dialog.root.getByTestId("agent-model-picker")).toHaveCount(0);
    await dialog.laneName.fill("Readme badges");
    await dialog.create.click();

    await expect(pages.lane.heading("Readme badges")).toBeVisible();
    await expect(page).toHaveURL(laneUrl);
    await expect(pages.lane.emptyLane).toBeVisible();
    await pages.lane.startBox.fill(scenario.edit("README.md", "Add build status badges"));
    await pages.lane.agentPicker.click();
    const picker = new AgentModelPicker(page);
    await picker.pickModel("Codex", "GPT-6-Luna");
    await pages.lane.agentPicker.click();
    await picker.setEffort("High");
    await picker.close();
    await expect(pages.lane.agentPicker).toHaveAccessibleName("Agent and model: Codex · GPT-6-Luna · High");
    await pages.lane.startAgent.click();
    await pages.lane.expectMessage(scenarioReplies.edit("README.md", "Add build status badges"));
    expect(
      rows(laneforge.sandbox).query(
        "select s.model, s.effort from agent_sessions s join lanes l on l.id = s.lane_id where l.branch = ?",
        "lf/readme-badges"
      )
    ).toEqual([{ model: "gpt-6-luna", effort: "high" }]);
    await expect
      .poll(() => (existsSync(laneforge.sandbox.agentArgsLog) ? readFileSync(laneforge.sandbox.agentArgsLog, "utf8") : ""))
      .toMatch(/codex\trequest\t.*"model":"gpt-6-luna"/);
    expect(readFileSync(laneforge.sandbox.agentArgsLog, "utf8")).toMatch(/codex\trequest\t.*"effort":"high"/);
    await pages.lane.expectMessage(scenarioReplies.edit("README.md", "Add build status badges"));
    await expect(await pages.lane.showDiffOf(/^Diff of .*README\.md$/)).toContainText("+Add build status badges");
  }
);

test(
  "conflict radar shows two lanes that edit the same file and compares them",
  covers("overlap.pair.compare"),
  async ({ page, pages, seed }) => {
    const repo = await seed.repo();
    await seed.overlappingLanes(repo, { names: ["install-docs", "readme-badges"] });
    await page.goto("/");
    await pages.repositories.open();
    const summary = pages.repositories.overlapSummary();
    await expect(summary).toBeVisible({ timeout: 30_000 });
    await summary.getByRole("button", { name: "View overlaps" }).click();
    await expect(page).toHaveURL(/#\/repositories\/[^/]+\/overlap\?overlap=conflicts$/);
    const conflict = pages.repositories.overlapConflict("install-docs", "readme-badges");
    await expect(conflict).toBeVisible();
    await expect(conflict).toContainText("README.md");
    await conflict.getByRole("button", { name: "Compare" }).click();
    await page.getByRole("menuitem", { name: "README.md in install-docs" }).click();
    await expect(page).toHaveURL(/#\/repositories\/[^/]+\/lanes\/[^?]+\?view=diff&path=README\.md$/);
    await expect(pages.lane.diffEditor.getByText("First lane")).toBeVisible();
  }
);

test(
  "new lane: create two tasks from the task picker, link both, then start the lane with them as context",
  covers("newLane.pickTasks", "newLane.taskPicker.newTask", "newTask.submit", "newTask.title"),
  async ({ page, pages, seed, laneforge }) => {
    await seed.repo({ name: "demo-app" });
    await page.goto("/");
    await pages.repositories.open();
    const dialog = await pages.repositories.openNewLaneDialog();
    await dialog.laneName.click();

    await page.keyboard.press("ControlOrMeta+t");
    const search = page.getByRole("combobox", { name: "Search tasks" });
    await search.fill("Write the changelog");
    await expect(page.getByRole("listbox", { name: "Tasks" }).getByRole("option")).toHaveText(["New task"]);
    await search.press("Enter");
    const create = page.getByRole("dialog", { name: "New task" });
    await expect(create.getByRole("textbox", { name: "Title" })).toHaveValue("Write the changelog");
    await expect(create.getByRole("combobox", { name: "Status" })).toHaveText("To do");
    await expect(create.getByText(/^Tasks in demo-app need a prefix, like /)).toBeVisible();
    await create.getByRole("button", { name: "Task prefix: No prefix" }).click();
    const prefix = page.getByRole("dialog", { name: "Task prefix for demo-app" });
    await prefix.getByRole("textbox", { name: "Task prefix" }).fill("demo");
    await prefix.getByRole("textbox", { name: "Task prefix" }).press("Enter");
    await expect(prefix).toHaveCount(0);
    await create.getByRole("button", { name: /^Create task/ }).click();
    await expect(create).toHaveCount(0);
    await expect(page.getByRole("option", { name: /Write the changelog/ })).toHaveAttribute("aria-selected", "true");
    await search.fill("Tag the release");
    await page.getByRole("option", { name: "New task" }).click();
    await expect(create.getByRole("textbox", { name: "Title" })).toHaveValue("Tag the release");
    await page.keyboard.press("ControlOrMeta+Enter");
    await expect(create).toHaveCount(0);
    await expect(page.getByRole("option", { name: /Tag the release/ })).toHaveAttribute("aria-selected", "true");
    await page.keyboard.press("Escape");

    await expect(dialog.tasks).toHaveText(["DEMO-1Write the changelog", "DEMO-2Tag the release"]);
    await expect(dialog.laneName).toHaveValue("Write the changelog");
    await expect(dialog.derivedBranch).toHaveText("lf/demo-1-write-the-changelog");
    await dialog.create.click();

    await expect(page).toHaveURL(laneUrl);
    await expect(pages.lane.taskContext.getByTestId("task-chip")).toHaveText(["DEMO-1Write the changelog", "DEMO-2Tag the release"]);
    await pages.lane.startWith("Keep it short");
    await expect(pages.lane.message("Task DEMO-1: Write the changelog").first()).toBeVisible();
    await expect(pages.lane.message("Task DEMO-2: Tag the release").first()).toBeVisible();

    const db = rows(laneforge.sandbox);
    const [first] = db.query<{ id: string }>("select id from tasks where title = ?", "Write the changelog");
    const [second] = db.query<{ id: string }>("select id from tasks where title = ?", "Tag the release");
    const links = db.query<{ task_id: string }>(
      "select tl.task_id from task_lanes tl join lanes l on l.id = tl.lane_id where l.branch = ? order by tl.task_id",
      "lf/demo-1-write-the-changelog"
    );
    expect(links).toEqual([{ task_id: first.id }, { task_id: second.id }].sort((left, right) => left.task_id.localeCompare(right.task_id)));

    const detail = await pages.tasks.gotoTask(first.id);
    await detail.expectKey("DEMO-1");
    await expect(detail.header.getByText("demo-app · In progress")).toBeVisible();
  }
);

test(
  "create a lane from a task without an agent, then start it with the task and another one as context",
  covers("taskDetail.startLane", "startLane.fields", "startLane.submit", "lane.start.addTask", "lane.start.removeTask", "lane.start.pickMode"),
  async ({ page, pages, seed, laneforge }) => {
    const repo = await seed.repo({ name: "demo-app", prefix: "demo" });
    const changelog = await seed.task(repo, { title: "Write the changelog", description: "List every user-facing change." });
    const release = await seed.task(repo, { title: "Tag the release" });
    const detail = await pages.tasks.gotoTask(changelog.id);
    await detail.expectKey("DEMO-1");
    await detail.startLane.click();

    const dialog = new StartLaneDialog(page, "DEMO-1");
    await dialog.expectOpen();
    await expect(dialog.task).toBeVisible();
    await expect(dialog.root.getByRole("textbox")).toHaveCount(1);
    await expect(dialog.branch).toHaveValue("demo-1-write-the-changelog");
    await dialog.branch.fill("docs/changelog");
    await dialog.submit.click();

    await expect(page).toHaveURL(laneUrl);
    await expect(pages.lane.emptyLane).toBeVisible();
    const db = rows(laneforge.sandbox);
    expect(branches(repo.path)).toContain("docs/changelog");
    expect(db.sessionsInLane("docs/changelog")).toHaveLength(0);
    await expect(pages.lane.taskContext.getByTestId("task-chip")).toHaveText(["DEMO-1Write the changelog"]);
    await expect(pages.lane.startBox).toHaveValue("");
    await expect(pages.lane.startBox).toBeFocused();

    await pages.lane.addTask.click();
    await page.getByRole("combobox", { name: "Search tasks" }).fill("Tag the release");
    await page.keyboard.press("Enter");
    await page.keyboard.press("Escape");
    await expect(pages.lane.taskContext.getByTestId("task-chip")).toHaveText(["DEMO-1Write the changelog", "DEMO-2Tag the release"]);
    await pages.lane.taskContext.getByRole("button", { name: "Remove task DEMO-2" }).click();
    await expect(pages.lane.taskContext.getByTestId("task-chip")).toHaveCount(1);
    await expect(async () => {
      if ((await page.getByRole("menuitemradio", { name: /Plan only/ }).count()) === 0) {
        await pages.lane.permissionMode.click();
      }
      await page.getByRole("menuitemradio", { name: /Plan only/ }).click({ timeout: 2_000 });
      await expect(pages.lane.permissionMode).toHaveAccessibleName("Permission mode: Plan only", { timeout: 1_000 });
    }).toPass();
    await pages.lane.addTask.click();
    await page.getByRole("combobox", { name: "Search tasks" }).fill("Tag the release");
    await page.keyboard.press("Enter");
    await page.keyboard.press("Escape");
    await pages.lane.startWith("Keep it short");

    await expect(pages.lane.message("Task DEMO-1: Write the changelog").first()).toBeVisible();
    await expect(pages.lane.message("Task DEMO-2: Tag the release").first()).toBeVisible();
    await expect(pages.lane.message(/Keep it short/).first()).toBeVisible();
    const sessions = db.sessionsInLane("docs/changelog");
    expect(sessions).toHaveLength(1);
    const links = db.query<{ task_id: string }>(
      "select tl.task_id from task_lanes tl join lanes l on l.id = tl.lane_id where l.branch = ? order by tl.task_id",
      "docs/changelog"
    );
    expect(links).toEqual([{ task_id: changelog.id }, { task_id: release.id }].sort((left, right) => left.task_id.localeCompare(right.task_id)));
  }
);

test(
  "a lane start with a task waits for the agent catalog and keeps the task",
  covers("lane.start.addTask", "lane.start.submit"),
  async ({ page, pages, seed }) => {
    const repo = await seed.repo({ name: "demo-app", prefix: "demo" });
    await seed.task(repo, { title: "Write the changelog" });
    const lane = await seed.lane(repo);
    let releaseCatalog: () => void = () => undefined;
    const catalogReleased = new Promise<void>((resolve) => {
      releaseCatalog = resolve;
    });
    await page.route("**/api/agent-catalog", async (route) => {
      await catalogReleased;
      await route.continue();
    });
    await pages.lane.goto(repo.id, lane.id);
    await pages.lane.addTask.click();
    await page.getByRole("option", { name: /Write the changelog/ }).click();
    await page.keyboard.press("Escape");
    await pages.lane.startBox.fill("Keep it short");
    await expect(pages.lane.startAgent).toBeDisabled();
    await expect(page.getByLabel("Start agent: Checking the installed agents.")).toBeVisible();

    releaseCatalog();
    await pages.lane.startAgent.click();
    await pages.lane.expectMessage("Task DEMO-1: Write the changelog");
  }
);

test(
  "create a lane with a name and a custom branch, then rename it",
  covers("newLane.editBranch", "repositories.tree.laneMenu.rename", "renameLane.submit", "lane.title.renameInline"),
  async ({ page, pages, seed, laneforge }) => {
    const repo = await seed.repo({ name: "demo-app" });
    const taken = await seed.lane(repo, { name: "Taken", branch: "feature/taken" });
    await page.goto("/");
    await pages.repositories.open();
    const dialog = await pages.repositories.openNewLaneDialog();
    await expect(dialog.laneName).toBeFocused();
    await dialog.laneName.fill("Login: OAuth flow");
    await expect(dialog.derivedBranch).toHaveText("lf/login-oauth-flow");
    await dialog.editBranch.click();
    await expect(dialog.branch).toHaveValue("lf/login-oauth-flow");
    await dialog.branch.fill(taken.branch);
    await expect(dialog.root.getByRole("alert")).toHaveText("A branch with this name already exists.");
    await dialog.branch.fill("feature/oauth-login");
    await expect(dialog.root.getByRole("alert")).toHaveCount(0);
    await dialog.create.click();

    await expect(page).toHaveURL(laneUrl);
    await expect(pages.lane.heading("Login: OAuth flow")).toBeVisible();
    await expect(pages.lane.branch).toHaveText("feature/oauth-login");
    expect(branches(repo.path)).toContain("feature/oauth-login");
    const db = rows(laneforge.sandbox);
    const created = db.lane("feature/oauth-login");
    expect(created.name).toBe("Login: OAuth flow");
    expect(path.basename(created.worktree_path)).toBe("feature-oauth-login");

    await (await pages.repositories.laneMenu("Login: OAuth flow")).choose("Rename lane…");
    const rename = new RenameLaneDialog(page);
    await expect(rename.root).toContainText("feature/oauth-loginstays the same");
    await rename.rename("OAuth login");
    await expect(pages.lane.heading("OAuth login")).toBeVisible();
    await expect(pages.repositories.laneButton("OAuth login")).toBeVisible();

    await pages.lane.renameInline("OAuth login, take two");
    await expect(pages.lane.heading("OAuth login, take two")).toBeVisible();
    await expect(pages.lane.branch).toHaveText("feature/oauth-login");
    await expect.poll(() => db.lane("feature/oauth-login").name).toBe("OAuth login, take two");
    expect(branches(repo.path)).toContain("feature/oauth-login");
    expect(branches(repo.path)).not.toContain("lf/oauth-login");
  }
);

test(
  "archive a lane, show archived lanes, then delete it with its worktree and branch",
  covers("repositories.tree.laneMenu.archive", "repositories.tree.filterMenu", "repositories.tree.laneMenu.delete"),
  async ({ page, pages, seed, api, laneforge }) => {
    const repo = await seed.repo();
    const lane = await seed.lane(repo, { name: "install-docs" });
    const session = await seed.agentSession(lane);
    await api.stopAgent(session.id);
    await page.goto("/");
    await pages.repositories.open();

    const menu = await pages.repositories.laneMenu("install-docs");
    await menu.choose("Archive lane");
    await pages.shell.expectToast("Archived install-docs");
    await expect(pages.repositories.laneButton("install-docs")).toHaveCount(0);
    const db = rows(laneforge.sandbox);
    await expect.poll(() => db.sessionsInLane(lane.branch).every((session) => session.archived_at !== null)).toBe(true);

    await pages.repositories.showArchived();
    await expect(pages.repositories.laneButton("install-docs")).toBeVisible();
    await (await pages.repositories.laneMenu("install-docs")).choose("Delete lane…");
    const confirm = page.getByRole("alertdialog", { name: "Delete install-docs?" });
    await expect(confirm.getByRole("checkbox", { name: /Delete the worktree and branch lf\/install-docs/ })).toBeChecked();
    await confirm.getByRole("button", { name: "Delete lane", exact: true }).click();
    await expect(pages.repositories.laneButton("install-docs")).toHaveCount(0);
    await expect(page.getByText("install-docs deleted", { exact: true })).toBeVisible({ timeout: 30_000 });

    await expect.poll(() => existsSync(lane.worktree), { timeout: 30_000 }).toBe(false);
    await expect.poll(() => db.query("select id from agent_sessions where kind = 'managed' and deleted_at is null").length, { timeout: 30_000 }).toBe(0);
    await expect.poll(() => branches(repo.path), { timeout: 30_000 }).toEqual(["main"]);
    expect(worktreePaths(repo.path)).toEqual([serverPath(repo.path)]);
    expect(git(repo.path, "status", "--porcelain")).toBe("");
  }
);
