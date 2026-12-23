import { covers } from "./actions/covers";
import { test, expect } from "./support/fixtures";
import { rows } from "./support/rows";
import { scenario, scenarioReplies, type AgentId } from "./support/scenarios";

for (const agent of ["claude-code", "codex"] as AgentId[]) {
  test(
    `allow a ${agent} command approval once from the home lane panel`,
    covers("home.filter.setState", "home.attention.select", "pending.approval.allowOnce"),
    async ({ page, pages, seed, laneforge }) => {
      const repo = await seed.repo();
      const lane = await seed.lane(repo, { name: "approvals" });
      await seed.agentSession(lane, { agent, prompt: scenario.approval("pnpm lint"), waitFor: null });

      await seed.lane(repo, { name: "quiet" });

      await pages.home.goto();
      await expect(pages.home.laneAttention("approvals")).toHaveAccessibleName(/^1 thing needs you: Approval: /);
      await pages.home.toggleStateFilter("Needs you");
      await expect(pages.home.laneRow("quiet")).toHaveCount(0);
      await page.getByRole("button", { name: "Remove filter Status: Needs you" }).click();
      await expect(pages.home.laneRow("quiet")).toBeVisible();
      const panel = await pages.home.selectLaneByAttention("approvals");
      await expect(panel.requests.getByText("pnpm lint").first()).toBeVisible();
      await panel.allowOnce();
      await expect(panel.conversation.getByText(scenarioReplies.approved("pnpm lint"))).toBeVisible();

      await pages.lane.goto(repo.id, lane.id);
      await pages.lane.expectMessage(scenarioReplies.approved("pnpm lint"));
      expect(rows(laneforge.sandbox).resolvedInputs()).toEqual([{ tool_name: "Bash", decision: "allow" }]);
      await expect.poll(() => rows(laneforge.sandbox).sessionsInLane(lane.branch)[0].status).toBe("idle");
    }
  );
}

test(
  "approve a command from the lane chat while typed letters stay in the composer",
  covers("pending.approval.allowOnce", "agent.pendingBanner.toggle"),
  async ({ page, pages, seed, laneforge }) => {
    const repo = await seed.repo();
    const lane = await seed.lane(repo, { name: "chat approvals" });
    await seed.agentSession(lane, { agent: "claude-code", prompt: scenario.approval("pnpm lint"), waitFor: null });

    await pages.lane.goto(repo.id, lane.id);
    await expect(pages.lane.pendingRequests.getByText("pnpm lint").first()).toBeVisible();
    await expect(pages.lane.pendingRequests).not.toContainText("Approval");
    await expect(page.getByRole("button", { name: "Deny and send" })).toBeVisible();

    await pages.lane.composer.click();
    await pages.lane.composer.pressSequentially("ad");
    await expect(pages.lane.composer).toHaveValue("ad");
    await expect(pages.lane.pendingRequests).toBeVisible();
    expect(rows(laneforge.sandbox).resolvedInputs()).toEqual([]);
    await pages.lane.composer.fill("");

    await pages.lane.allowOnce();
    await pages.lane.expectMessage(scenarioReplies.approved("pnpm lint"));
    expect(rows(laneforge.sandbox).resolvedInputs()).toEqual([{ tool_name: "Bash", decision: "allow" }]);
  }
);

test(
  "a finished terminal response stays unread until it is opened",
  covers("home.panel.openResponse"),
  async ({ page, pages, seed, laneforge }) => {
    const repo = await seed.repo();
    const sessionId = "6f1d2c3b-0a9e-4e7d-8c1b-2a3f4e5d6c7b";
    seed.claudeTranscript(repo.path, sessionId, [
      { role: "user", text: "Fix the flaky login test" },
      { role: "assistant", text: "Looking at the login test now." }
    ]);
    await seed.importTerminalSessions([{ agentId: "claude-code", externalSessionId: sessionId }]);
    await pages.home.goto();

    seed.claudeTranscript(repo.path, sessionId, [{ role: "assistant", text: "Fixed the flaky login test.", finished: true }]);
    const responseReady = page.getByRole("button", { name: /^main\b.*Response ready/ });
    await expect(responseReady).toBeVisible({ timeout: 30_000 });
    await expect(pages.home.attention).toHaveCount(0);
    const unread = () => rows(laneforge.sandbox).sessionByExternalId(sessionId);
    expect(unread().reviewed_sequence).toBeNull();

    const main = await pages.home.selectLane("main");
    await main.openResponse.click();
    await expect(page).toHaveURL(/[?&]event=\d+$/);
    await pages.lane.expectMessage("Fixed the flaky login test.");
    await expect.poll(() => unread().reviewed_sequence).toBe(unread().last_response_sequence);

    await pages.home.open();
    await expect(responseReady).toHaveCount(0);
  }
);
