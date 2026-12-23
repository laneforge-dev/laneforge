import { existsSync, mkdirSync, writeFileSync } from "node:fs";
import path from "node:path";
import { covers } from "./actions/covers";
import { DeleteLaneDialog } from "./pages";
import { test, expect } from "./support/fixtures";
import type { Sandbox } from "./support/sandbox";
import type { SeededLane, Seeder } from "./support/seed";

const sessionIds = ["3c5e7a91-2b4d-4f6a-8c0e-1a3b5c7d9e0f", "7d9f1b3a-4c6e-4a8b-9d0f-2b4c6d8e0a1c"];

async function importedSession(seed: Seeder, sandbox: Sandbox, lane: SeededLane, sessionId: string) {
  const transcript = seed.claudeTranscript(lane.worktree, sessionId, [
    { role: "user", text: "Document the install steps" },
    { role: "assistant", text: "The install steps are documented.", finished: true }
  ]);
  const fileHistory = path.join(sandbox.home, ".claude", "file-history", sessionId);
  mkdirSync(fileHistory, { recursive: true });
  writeFileSync(path.join(fileHistory, "README.md@v1"), "# Demo app\n");
  await seed.importTerminalSessions([{ agentId: "claude-code", externalSessionId: sessionId }]);
  return { transcript, fileHistory };
}

for (const removeAgentFiles of [false, true]) {
  const outcome = removeAgentFiles ? "and the other agent files when chosen" : "and keeps the other agent files by default";

  test(
    `deleting a lane deletes its transcripts ${outcome}`,
    covers("repositories.tree.laneMenu.delete", "lane.delete.confirm", "lane.delete.toggleAgentFiles"),
    async ({ page, pages, seed, laneforge }) => {
      const repo = await seed.repo();
      const lane = await seed.lane(repo, { name: "install-docs" });
      const { transcript, fileHistory } = await importedSession(seed, laneforge.sandbox, lane, sessionIds[0]);
      await page.goto("/");
      await pages.repositories.open();

      await (await pages.repositories.laneMenu("install-docs")).choose("Delete lane…");
      const dialog = new DeleteLaneDialog(page, "install-docs");
      await expect(dialog.root.getByText(path.basename(transcript))).toBeVisible();
      await expect(dialog.agentFiles).not.toBeChecked();
      await dialog.agentFiles.setChecked(removeAgentFiles);
      await dialog.submit.click();

      await expect(page.getByText("install-docs deleted", { exact: true })).toBeVisible({ timeout: 30_000 });
      expect(existsSync(transcript)).toBe(false);
      expect(existsSync(fileHistory)).toBe(!removeAgentFiles);
    }
  );

  test(
    `deleting all lanes deletes their transcripts ${outcome}`,
    covers("repositories.tree.repoMenu.deleteAll", "repositories.lanesBulk.confirm", "repositories.lanesBulk.deleteAgentFiles"),
    async ({ page, pages, seed, laneforge, guards }) => {
      guards.allowDuplicateRequest(/^\/api\/(agents\?|repos\/[^/]+\/radar$)/);
      const repo = await seed.repo();
      const first = await importedSession(seed, laneforge.sandbox, await seed.lane(repo, { name: "install-docs" }), sessionIds[0]);
      const second = await importedSession(seed, laneforge.sandbox, await seed.lane(repo, { name: "release-notes" }), sessionIds[1]);
      await page.goto("/");
      await pages.repositories.open();

      await expect(pages.repositories.laneButton("install-docs")).toBeVisible();
      await expect(pages.repositories.laneButton("release-notes")).toBeVisible();
      await (await pages.repositories.repositoryMenu(repo.name)).choose("Delete all lanes…");
      const dialog = page.getByRole("alertdialog", { name: `Delete all 2 lanes in ${repo.name}?` });
      await expect(dialog).toContainText("transcripts are deleted from disk");
      const agentFiles = dialog.getByRole("checkbox", { name: /Also delete other agent files/ });
      await expect(agentFiles).not.toBeChecked();
      await agentFiles.setChecked(removeAgentFiles);
      await dialog.getByRole("button", { name: "Delete 2 lanes" }).click();

      for (const files of [first, second]) {
        await expect.poll(() => existsSync(files.transcript), { timeout: 30_000 }).toBe(false);
      }
      await expect(pages.repositories.laneButton("install-docs")).toHaveCount(0, { timeout: 30_000 });
      await expect(pages.repositories.laneButton("release-notes")).toHaveCount(0, { timeout: 30_000 });
      for (const files of [first, second]) {
        expect(existsSync(files.fileHistory)).toBe(!removeAgentFiles);
      }
    }
  );
}
