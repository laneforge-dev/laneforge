import { existsSync } from "node:fs";
import { covers } from "./actions/covers";
import { ConfirmDialog, laneUrl } from "./pages";
import { test, expect } from "./support/fixtures";
import { rows } from "./support/rows";
import { scenarioReplies } from "./support/scenarios";

const claudeSessionId = "6f1d2c3b-0a9e-4e7d-8c1b-2a3f4e5d6c7b";
const codexThreadId = "0b7e9a52-4c1d-4f3e-9a8b-6d5c4b3a2f10";
const takeOverSessionId = "8a2e4b6c-1d3f-4a5b-9c7d-0e1f2a3b4c5d";

test(
  "agents started in a terminal on the main checkout are imported into the read-only main lane",
  covers("repositories.header.importSessions", "importSessions.selectSession", "importSessions.submit"),
  async ({ page, pages, seed, laneforge }) => {
    const repo = await seed.repo();
    const claudeLog = seed.claudeTranscript(repo.path, claudeSessionId, [
      { role: "user", text: "Fix the flaky login test" },
      { role: "assistant", text: "Looking at the login test now." }
    ]);
    const rollout = seed.codexRollout(repo.path, codexThreadId, [
      { role: "user", text: "Speed up the CI cache" },
      { role: "assistant", text: "Checking the CI cache keys." }
    ]);
    const db = rows(laneforge.sandbox);
    await page.goto("/");
    await pages.repositories.open();
    const dialog = await pages.repositories.openImportSessions();
    const claude = dialog.candidate(/Fix the flaky login test/);
    const codex = dialog.candidate(/Speed up the CI cache/);
    await expect(claude).toBeVisible({ timeout: 30_000 });
    await expect(codex).toBeVisible({ timeout: 30_000 });
    await expect(pages.repositories.laneButton("main")).toHaveCount(0);
    expect(db.query("select id from agent_sessions where kind = 'observed' and repository_id is not null")).toHaveLength(0);

    await claude.check();
    await codex.check();
    await dialog.importButton(2).click();
    await dialog.expectClosed();
    const main = pages.repositories.laneButton("main");
    await expect(main).toBeVisible({ timeout: 30_000 });
    await main.click();
    await expect(page).toHaveURL(laneUrl);
    await page.reload();
    await expect(page.getByText(/^Session \d · Codex · .* · Speed up the CI cache$/)).toBeVisible();
    await expect(page.getByText(/^Session \d · Claude · .* · Fix the flaky login test$/)).toBeVisible();
    await expect(page.getByText("Looking at the login test now.").or(page.getByText("Checking the CI cache keys."))).toHaveCount(1);
    await expect(pages.lane.readOnly).toBeVisible();
    await expect(pages.lane.composer).toHaveCount(0);
    expect(db.query<{ agent_id: string }>("select agent_id from agent_sessions where kind = 'observed' order by agent_id").map((row) => row.agent_id)).toEqual([
      "claude-code",
      "codex"
    ]);

    await main.click({ button: "right" });
    await expect(page.getByRole("menuitem", { name: "Delete chat…" })).toHaveCount(0);
    await expect(page.getByRole("menuitem", { name: "Delete lane…" })).toHaveCount(0);
    await page.keyboard.press("Escape");
    expect(existsSync(claudeLog)).toBe(true);
    expect(existsSync(rollout)).toBe(true);
  }
);

test(
  "take over a terminal session from the home lane panel and keep working there",
  covers("home.panel.composer.send"),
  async ({ page, pages, seed, laneforge }) => {
    const repo = await seed.repo();
    const lane = await seed.lane(repo, { name: "install-docs" });
    seed.claudeTranscript(lane.worktree, takeOverSessionId, [{ role: "user", text: "Speed up the startup path" }]);
    await seed.importTerminalSessions([{ agentId: "claude-code", externalSessionId: takeOverSessionId }]);

    await pages.home.goto();
    const card = await pages.home.selectLane("install-docs");
    await expect(card.root.getByText("View only · not connected")).toBeVisible({ timeout: 30_000 });
    await card.continueInLaneforge.click();
    await new ConfirmDialog(page).confirm("Take over");
    await expect(card.composer).toBeFocused();
    await expect(card.root.getByText(/View only/)).toHaveCount(0);
    const status = () => rows(laneforge.sandbox).sessionByExternalId(takeOverSessionId);
    expect(status()).toMatchObject({ kind: "managed", status: "resumable" });

    await card.send("Profile the startup");
    await expect(card.root.getByText(scenarioReplies.answer("Profile the startup"))).toBeVisible({ timeout: 30_000 });
    await expect.poll(() => status().status).toBe("idle");
  }
);

test(
  "a taken-over session is still ready to continue after the host restarts",
  async ({ page, pages, seed, api, laneforge, guards }) => {
    const repo = await seed.repo();
    const lane = await seed.lane(repo, { name: "install-docs" });
    seed.claudeTranscript(lane.worktree, takeOverSessionId, [{ role: "user", text: "Speed up the startup path" }]);
    await seed.importTerminalSessions([{ agentId: "claude-code", externalSessionId: takeOverSessionId }]);
    const imported = rows(laneforge.sandbox).sessionByExternalId(takeOverSessionId);
    await api.continueAgent(imported.id, { terminalClosed: true });
    await expect.poll(() => rows(laneforge.sandbox).sessionByExternalId(takeOverSessionId).kind).toBe("managed");

    guards.pause();
    await page.goto("about:blank");
    await laneforge.restart();
    guards.resume();
    await pages.home.goto();

    await expect(page.getByRole("button", { name: /^install-docs .*(Idle|Response ready)/ })).toBeVisible({ timeout: 30_000 });
    const card = await pages.home.selectLane("install-docs");
    expect(rows(laneforge.sandbox).sessionByExternalId(takeOverSessionId)).toMatchObject({ kind: "managed", status: "resumable" });
    await card.send("Continue after the restart");
    await expect(card.root.getByText(scenarioReplies.answer("Continue after the restart"))).toBeVisible({ timeout: 30_000 });
  }
);
