import { test, expect } from "./support/fixtures";
import type { AgentId } from "./support/scenarios";

for (const agent of ["claude-code", "codex"] as AgentId[]) {
  test(`${agent} answers a prompt in a lane`, { tag: "@real-agents" }, async ({ pages, seed }) => {
    const repo = await seed.repo();
    const lane = await seed.lane(repo);
    await seed.agentSession(lane, { agent, prompt: "Reply with exactly the word READY and nothing else.", waitFor: ["Idle", "Failed"] });
    await pages.lane.goto(repo.id, lane.id);
    await expect(pages.lane.conversation.getByText(/READY/).first()).toBeVisible();
  });
}
