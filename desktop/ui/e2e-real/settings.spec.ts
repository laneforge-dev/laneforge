import { mkdirSync } from "node:fs";
import path from "node:path";
import { covers } from "./actions/covers";
import { ScanFolderDialog } from "./pages";
import { escapeRegExp } from "./pages/shell";
import { test, expect } from "./support/fixtures";
import { fakeTool } from "./support/paths";
import { rows } from "./support/rows";
import { serverPath } from "./support/sandbox";

test.describe("with no agent CLIs configured", () => {
  test.use({ agents: "missing" });

  test(
    "register a repository and point Laneforge at the agent CLIs",
    covers("settings.repositories.add", "settings.agents.changeExecutable", "settings.executable.submit"),
    async ({ page, pages, seed, laneforge }) => {
      const repository = seed.gitRepo({ name: "demo-app" });
      await page.goto("/");
      await pages.settings.open("Repositories");

      await pages.settings.addRepository().click();
      await pages.shell.enterFolderPath(repository.path);
      await expect(page).toHaveURL(/#\/repositories\/[0-9a-f-]+$/);
      await expect(page.locator("[data-slot=topbar] [data-full-text]").first()).toHaveAttribute("data-full-text", new RegExp(escapeRegExp(serverPath(repository.path))));
      expect(rows(laneforge.sandbox).query("select path, base_branch from repositories")).toEqual([
        { path: serverPath(repository.path), base_branch: "main" }
      ]);

      await pages.settings.open("Agents");
      const claude = pages.settings.agentCard("Claude");
      const codex = pages.settings.agentCard("Codex");
      await expect(claude.root).toContainText("Needs attention");
      await expect(codex.root).toContainText("Needs attention");
      await claude.setExecutable(fakeTool("claude"));
      await codex.setExecutable(fakeTool("codex"));
      await expect(claude.root).toContainText("2.1.0");
      await expect(codex.root).toContainText("0.178.0");

      const stored = laneforge.sandbox.readSettings("agents") as { agents: Record<string, { executablePath: string | null }> };
      expect(stored.agents["claude-code"].executablePath).toBe(fakeTool("claude"));
      expect(stored.agents.codex.executablePath).toBe(fakeTool("codex"));
      const agents = page.getByRole("region", { name: "Agents", exact: true });
      await expect(agents.getByText("Ready", { exact: true })).toHaveCount(2);
      await expect(page.getByText("Plugin installed", { exact: true })).toHaveCount(2);
      await expect(page.getByText(/plugin needs attention/)).toHaveCount(0);
    }
  );
});

test(
  "scan a folder for repositories without adding any",
  covers("settings.repositories.scan", "scanFolder.cancel"),
  async ({ page, pages, seed, laneforge }) => {
    const repo = await seed.repo({ name: "demo-app" });
    const root = laneforge.sandbox.repositories;
    seed.gitRepo({ name: "scratch", parent: path.join(root, "projects"), empty: true });
    mkdirSync(path.join(root, "node_modules"), { recursive: true });
    seed.gitRepo({ name: "dependency", parent: path.join(root, "node_modules"), empty: true });
    await page.goto("/");
    await pages.settings.open("Repositories");

    await pages.settings.scanFolder().click();
    await pages.shell.enterFolderPath(root);

    const dialog = new ScanFolderDialog(page);
    const list = dialog.list(path.basename(root));
    await expect(list.getByRole("listitem")).toHaveCount(2);
    await expect(list.getByRole("checkbox", { name: "Select demo-app" })).toBeChecked();
    await expect(list.getByRole("checkbox", { name: "Select demo-app" })).toBeDisabled();
    await expect(list.getByRole("checkbox", { name: "Select scratch" })).toBeDisabled();
    await expect(list.getByText("No commits", { exact: true })).toBeVisible();
    await expect(dialog.root.getByText("2 repositories · 1 already added")).toBeVisible();
    await expect(dialog.button("Add repositories")).toBeDisabled();
    await dialog.cancel();

    expect(rows(laneforge.sandbox).query("select path from repositories")).toEqual([{ path: serverPath(repo.path) }]);
  }
);

test(
  "theme mode and accent color persist across a reload",
  covers("settings.appearance.setDark", "settings.appearance.accentOpen", "settings.appearance.accentPick"),
  async ({ page, pages }) => {
    await page.goto("/");
    await pages.settings.open("Appearance");
    await pages.settings.themeMode("Dark").click();
    await pages.settings.accentColor().click();
    const hex = page.getByRole("textbox", { name: "Hex value" });
    await hex.fill("#22aa66");
    await hex.press("Enter");
    await page.keyboard.press("Escape");

    await page.reload();
    const root = page.locator("html");
    await expect(root).toHaveAttribute("data-theme", "dark");
    await expect(root).toHaveAttribute("data-resolved-theme", "dark");
    await expect.poll(() => root.evaluate((element) => element.style.getPropertyValue("--accent"))).toBe("#22aa66");
    await pages.settings.section("Appearance");
    await expect(pages.settings.themeMode("Dark")).toHaveAttribute("aria-checked", "true");
    await expect(page.getByRole("button", { name: "Accent color: #22aa66" })).toBeVisible();
  }
);
