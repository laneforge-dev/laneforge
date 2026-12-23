import { covers } from "./actions/covers";
import { test, expect } from "./support/fixtures";

test(
  "expand the lane diff, switch the layout, walk files and changes, then return to the compact view",
  covers("diff.expanded.open", "diff.expanded.shortcut", "diff.expanded.collapse", "diff.expanded.layout", "diff.expanded.fileKeys", "diff.expanded.changeKeys"),
  async ({ page, pages, seed }) => {
    const repo = await seed.repo();
    const lane = await seed.laneWithChanges(repo, {
      name: "install-docs",
      committed: {
        "README.md": "# Demo app\n\nA small app used by the Laneforge E2E suite.\n\nInstall with pnpm.\n",
        "docs/install.md": "# Install\n\nRun pnpm install.\n"
      },
      message: "Document the install steps"
    });
    await pages.lane.goto(repo.id, lane.id, "?view=diff");
    await expect(pages.lane.diffEditor).toBeVisible({ timeout: 30_000 });

    const expand = page.getByRole("button", { name: "Expand diff" });
    await expand.click();
    const dialog = page.getByRole("dialog", { name: "install-docs" });
    await expect(dialog).toBeVisible();
    await expect(dialog.getByText(`${lane.branch} against main`)).toBeVisible();
    await expect(dialog.getByRole("radio", { name: "Side by side" })).toHaveAttribute("aria-checked", "true");
    const editor = dialog.locator(".monaco-diff-editor");
    await expect(editor).toHaveClass(/side-by-side/);
    await expect(dialog.getByTestId("expanded-diff-before")).toBeVisible();
    await expect(dialog.getByTestId("expanded-diff-change-counter")).toHaveText(/^1 \/ \d+$/);

    await dialog.getByRole("radio", { name: "Unified" }).click();
    await expect(editor).not.toHaveClass(/side-by-side/);

    const files = dialog.getByTestId("expanded-diff-file-counter");
    await expect(files).toHaveText("2 / 2");
    await dialog.getByRole("button", { name: "Collapse diff" }).focus();
    await page.keyboard.press("k");
    await expect(files).toHaveText("1 / 2");
    await expect(page).toHaveURL(/[?&]path=docs%2Finstall\.md$/);
    await page.keyboard.press("n");
    await page.keyboard.press("j");
    await expect(files).toHaveText("2 / 2");
    await expect(page).toHaveURL(/[?&]path=README\.md$/);
    const selected = new URL(page.url()).hash;

    await page.keyboard.press("Escape");
    await expect(dialog).toBeHidden();
    await expect(expand).toBeFocused();
    expect(new URL(page.url()).hash).toBe(selected);
    await expect(pages.lane.diffEditor).toBeVisible();

    await page.keyboard.press("ControlOrMeta+Shift+Enter");
    await expect(dialog).toBeVisible();
    await expect(dialog.getByRole("radio", { name: "Unified" })).toHaveAttribute("aria-checked", "true");
    await page.keyboard.press("ControlOrMeta+Shift+Enter");
    await expect(dialog).toBeHidden();
  }
);
