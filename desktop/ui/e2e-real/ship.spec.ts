import { readFileSync } from "node:fs";
import path from "node:path";
import { covers } from "./actions/covers";
import { test, expect } from "./support/fixtures";
import { git } from "./support/git";
import { gitHubOwner } from "./support/seed";

test(
  "create a pull request from the lane Git panel against the remote",
  covers("lane.git.ship.primary", "lane.git.dialog.prTitleBody", "lane.git.dialog.pullRequest.submit"),
  async ({ page, pages, seed, laneforge }) => {
    const repo = await seed.repo({ name: "demo-app" });
    const lane = await seed.laneWithChanges(repo, {
      name: "install-docs",
      committed: { "README.md": "# demo-app\n\nDocument the install steps\n" },
      message: "Document the install steps"
    });
    await pages.lane.goto(repo.id, lane.id);
    const dialog = await pages.lane.openCreatePullRequest();
    await expect(dialog.title).not.toHaveValue("");
    await expect(dialog.description).toHaveValue(/- Document the install steps/);
    await dialog.description.fill("Adds install steps to the README.");
    await dialog.submit.click();
    await pages.shell.expectToast("Pull request created");
    await expect(page.getByText(`https://github.com/${gitHubOwner}/demo-app/pull/1`)).toBeVisible();
    await page.reload();
    await expect(page.getByRole("button", { name: /^#1 · open/ })).toBeVisible();
    await expect(page.getByRole("button", { name: "Merge pull request" })).toBeVisible();

    const remote = repo.remote ?? "";
    expect(git(remote, "branch", "--format=%(refname:short)").split("\n")).toContain(lane.branch);
    expect(git(remote, "log", "-1", "--format=%s", lane.branch)).toBe("Document the install steps");
    expect(laneforge.sandbox.readGhLog()).toMatch(new RegExp(`pr create .*--base main.*--head ${lane.branch}`));
  }
);

test(
  "commit uncommitted lane changes and merge the lane locally",
  covers("lane.git.ship.moreWays", "lane.git.dialog.pickFiles", "lane.git.dialog.commitMessage", "lane.git.dialog.mergeLocally.submit"),
  async ({ pages, seed }) => {
    const repo = await seed.repo();
    const lane = await seed.laneWithChanges(repo, {
      name: "readme-badges",
      committed: { "README.md": "# demo-app\n\nAdd build status badges\n" },
      uncommitted: { "CHANGELOG.md": "# Changelog\n\n- Build status badges\n" },
      message: "Add build status badges"
    });
    await pages.lane.goto(repo.id, lane.id);
    await expect(pages.lane.page.getByText("1 uncommitted")).toBeVisible({ timeout: 30_000 });
    const dialog = await pages.lane.openMergeLocally();
    await expect(dialog.commitFile("CHANGELOG.md")).toBeChecked();
    await dialog.commitMessage.fill("Add a changelog");
    await dialog.commitAndMerge.click();
    await pages.shell.expectToast("readme-badges merged into main");

    expect(lane.git("status", "--porcelain")).toBe("");
    expect(repo.git("branch", "--show-current")).toBe("main");
    expect(repo.git("log", "-1", "--format=%P", "main").split(" ")).toHaveLength(2);
    expect(repo.git("log", "--format=%s", "main")).toContain("Add a changelog");
    expect(readFileSync(path.join(repo.path, "CHANGELOG.md"), "utf8")).toContain("Build status badges");
    expect(readFileSync(path.join(repo.path, "README.md"), "utf8")).toContain("Add build status badges");
  }
);
