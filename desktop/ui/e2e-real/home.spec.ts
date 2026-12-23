import { existsSync } from "node:fs";
import { covers } from "./actions/covers";
import { test, expect } from "./support/fixtures";

test("first launch shows an empty home", covers("home.noRepositories.emptyState"), async ({ pages }) => {
  await pages.home.goto();
  await expect(pages.home.emptyNoRepositories).toBeVisible();
});

test("a reset removes every repository, lane, worktree and session", async ({ api, seed, laneforge, pages }) => {
  const repo = await seed.repo();
  const lane = await seed.lane(repo);
  await seed.agentSession(lane);
  expect(existsSync(lane.worktree)).toBe(true);

  await laneforge.reset();

  expect(await api.getRepositories()).toEqual([]);
  expect((await api.getAgents({ includeArchived: true })).sessions).toEqual([]);
  expect(existsSync(lane.worktree)).toBe(false);
  expect(existsSync(repo.path)).toBe(false);
  await pages.home.goto();
  await expect(pages.home.emptyNoRepositories).toBeVisible();
});
