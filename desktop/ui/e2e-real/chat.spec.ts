import { covers } from "./actions/covers";
import { test, expect } from "./support/fixtures";
import { rows } from "./support/rows";
import { scenario, scenarioReplies } from "./support/scenarios";

test("a follow-up prompt streams the agent's reply", covers("composer.send"), async ({ pages, seed }) => {
  const repo = await seed.repo();
  const { lane } = await seed.agentSession(await seed.lane(repo));
  await pages.lane.goto(repo.id, lane.id);
  await pages.lane.sendMessage("Summarize the change");
  await expect(pages.lane.message("Summarize the change").first()).toBeVisible();
  await pages.lane.expectMessage("Reading the lane for: Summarize the change");
  await pages.lane.expectMessage(scenarioReplies.answer("Summarize the change"));
});

test(
  "a screenshot goes to the agent as an image and a file by path",
  covers("composer.attachFiles"),
  async ({ page, pages, seed, laneforge }) => {
    const repo = await seed.repo();
    const { lane } = await seed.agentSession(await seed.lane(repo));
    await pages.lane.goto(repo.id, lane.id);
    const png = Buffer.from(
      "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8DwHwAFBQIAX8jx0gAAAABJRU5ErkJggg==",
      "base64"
    );
    await pages.lane.attachmentInput.setInputFiles([
      { name: "shot.png", mimeType: "image/png", buffer: png },
      { name: "notes.txt", mimeType: "text/plain", buffer: Buffer.from("remember the badges") }
    ]);
    await expect(pages.lane.attachments.getByText("notes.txt")).toBeVisible();
    await expect(pages.lane.send).toBeEnabled();
    await pages.lane.sendMessage("Check the screenshot");

    await pages.lane.expectMessage("I can see 1 image(s).");
    await pages.lane.expectMessage("Reading the lane for: Check the screenshot");
    await pages.lane.expectMessage(/notes\.txt \(text\/plain, 19 bytes\): .*attachments.*notes\.txt/);
    await expect(pages.lane.conversation.getByRole("img", { name: "shot.png" })).toBeVisible();
    await expect(pages.lane.conversation.getByText("notes.txt", { exact: true })).toBeVisible();
    await expect(pages.lane.attachments).toHaveCount(0);

    expect(laneforge.sandbox.attachmentFiles().some((entry) => entry.endsWith("notes.txt"))).toBe(true);
    expect(lane.git("status", "--porcelain", "--untracked-files=all")).not.toMatch(/shot\.png|notes\.txt/);
    expect(page.url()).toContain(lane.id);
  }
);

test("a chat draft survives navigation and a restart and is gone once sent", async ({ page, pages, seed }) => {
  const repo = await seed.repo();
  const lane = await seed.lane(repo, { name: "drafts" });
  await seed.agentSession(lane);
  await pages.lane.goto(repo.id, lane.id);
  await pages.lane.composer.fill("Finish the draft");

  await pages.home.open();
  const panel = await pages.home.selectLane("drafts");
  await expect(panel.composer).toHaveValue("Finish the draft");
  await page.reload();
  await pages.lane.goto(repo.id, lane.id);
  await expect(pages.lane.composer).toHaveValue("Finish the draft");

  await pages.lane.composer.press("ControlOrMeta+Enter");
  await pages.lane.expectMessage(scenarioReplies.answer("Finish the draft"));
  await page.reload();
  await pages.lane.expectMessage("Finish the draft");
  await expect(pages.lane.composer).toHaveValue("");
});

test("a start draft stays with its lane until the agent starts", async ({ page, pages, seed }) => {
  const repo = await seed.repo();
  const lane = await seed.lane(repo, { name: "first" });
  const other = await seed.lane(repo, { name: "second" });
  await pages.lane.goto(repo.id, lane.id);
  await pages.lane.startBox.fill("Start from here");

  await pages.lane.goto(repo.id, other.id);
  await expect(pages.lane.startBox).toHaveValue("");
  await pages.lane.goto(repo.id, lane.id);
  await page.reload();
  await expect(pages.lane.startBox).toHaveValue("Start from here");

  await pages.lane.startAgent.click();
  await pages.lane.expectMessage(scenarioReplies.answer("Start from here"));
  await expect(pages.lane.composer).toHaveValue("");
});

test("the agent runs the test suite three times", async ({ pages, seed }) => {
  const repo = await seed.repo();
  const { lane } = await seed.agentSession(await seed.lane(repo));
  await pages.lane.goto(repo.id, lane.id);
  await pages.lane.sendMessage(scenario.verify());
  await pages.lane.expectMessage(scenarioReplies.verify);
});

test(
  "end the session and continue it with a new message",
  covers("agent.header.end", "agent.endSession.confirm"),
  async ({ page, pages, seed, laneforge }) => {
    const repo = await seed.repo();
    const { lane } = await seed.agentSession(await seed.lane(repo));
    await pages.lane.goto(repo.id, lane.id);
    await pages.lane.endCurrentSession();
    await expect(pages.lane.endSession).toBeHidden();

    await pages.lane.sendMessage("Pick up where you left off");
    await pages.lane.expectMessage(scenarioReplies.answer("Pick up where you left off"));
    const sessions = rows(laneforge.sandbox).sessionsInLane(lane.branch);
    expect(sessions).toHaveLength(1);
    expect(sessions[0].total_cost_usd).toBeGreaterThan(0);
  }
);

test("a message sent during a reply waits below it and then stands before its own answer", covers("composer.sendWhileWorking"), async ({ page, pages, seed }) => {
  const repo = await seed.repo();
  const { lane } = await seed.agentSession(await seed.lane(repo));
  await pages.lane.goto(repo.id, lane.id);
  await pages.lane.sendMessage(scenario.longStream());
  await pages.lane.expectMessage(scenarioReplies.longStep);
  await pages.lane.sendMessage("Also this");
  await pages.lane.expectMessage(scenarioReplies.answer("Also this"));

  const expectReadingOrder = async () => {
    await pages.lane.expectMessage(scenarioReplies.answer("Also this"));
    const chat = await pages.lane.conversation.innerText();
    const places = [scenarioReplies.longStopped, "sent during the reply", scenarioReplies.answer("Also this")].map((text) => chat.indexOf(text));
    expect(places.every((place) => place >= 0)).toBe(true);
    expect(places).toEqual([...places].sort((left, right) => left - right));
  };
  await expectReadingOrder();
  await page.reload();
  await expectReadingOrder();
});

test("a stopped reply never says stopped and working at the same time", covers("composer.stop"), async ({ page, pages, seed }) => {
  const repo = await seed.repo();
  const { lane } = await seed.agentSession(await seed.lane(repo));
  await pages.lane.goto(repo.id, lane.id);
  await pages.lane.sendMessage(scenario.longStream());
  await pages.lane.expectMessage(scenarioReplies.longStep);
  await page.evaluate(() => {
    const state = globalThis as unknown as { sawBoth: boolean };
    state.sawBoth = false;
    new MutationObserver(() => {
      const chat = document.querySelector('ol[aria-label="Chat"]')?.parentElement?.textContent ?? "";
      const footer = chat.slice(chat.lastIndexOf("Still working, step"));
      state.sawBoth ||= footer.includes("Working…") && /Stopped(?! the long run)/.test(footer);
    }).observe(document.body, { childList: true, subtree: true, characterData: true });
  });
  await page.getByRole("button", { name: /^Stop/ }).click();
  await pages.lane.expectMessage(scenarioReplies.longStopped);
  await expect(page.getByText("Working…")).toHaveCount(0);
  await expect(pages.lane.conversation.getByText(/^Stopped ·/)).toBeVisible();

  expect(await page.evaluate(() => (globalThis as unknown as { sawBoth: boolean }).sawBoth)).toBe(false);
});
