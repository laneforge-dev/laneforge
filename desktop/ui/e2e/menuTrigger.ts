import { expect, type Locator, type Page } from "@playwright/test";

const longerThanTheCloseAnimation = 400;

async function expectOpen(page: Page, trigger: Locator) {
  await page.waitForTimeout(longerThanTheCloseAnimation);
  await expect(trigger).toHaveAttribute("aria-expanded", "true");
  await expect(page.getByRole("menu")).toBeVisible();
}

async function expectClosed(page: Page, trigger: Locator) {
  await expect(trigger).toHaveAttribute("aria-expanded", "false");
  await expect(page.getByRole("menu")).toBeHidden();
}

async function reopenWhileClosing(page: Page, trigger: Locator) {
  await expect(trigger).toHaveAttribute("aria-expanded", "false");
  await trigger.click();
  await expectOpen(page, trigger);
}

interface MenuToggleTarget {
  trigger: Locator;
  outside: Locator;
  closingItem: Locator;
}

export async function expectTriggerTogglesMenu(page: Page, { trigger, outside, closingItem }: MenuToggleTarget) {
  await trigger.click();
  await expectOpen(page, trigger);

  await trigger.click();
  await reopenWhileClosing(page, trigger);

  await trigger.click();
  await expectClosed(page, trigger);
  await expect(trigger).toBeFocused();

  await page.keyboard.press("Enter");
  await expectOpen(page, trigger);
  await page.keyboard.press("Escape");
  await expectClosed(page, trigger);
  await expect(trigger).toBeFocused();

  await page.keyboard.press("Enter");
  await expectOpen(page, trigger);
  await page.keyboard.press("Escape");
  await reopenWhileClosing(page, trigger);

  await closingItem.click();
  await reopenWhileClosing(page, trigger);

  await outside.click();
  await reopenWhileClosing(page, trigger);

  await outside.click();
  await expectClosed(page, trigger);
}
