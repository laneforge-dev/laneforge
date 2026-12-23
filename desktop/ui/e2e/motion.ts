import type { Page } from "@playwright/test";

export async function waitForAnimations(page: Page): Promise<void> {
  await page.evaluate(() =>
    Promise.all(
      document
        .getAnimations()
        .filter((animation) => animation.effect?.getComputedTiming().iterations !== Infinity)
        .map((animation) => animation.finished.catch(() => undefined))
    )
  );
}

export async function waitForMotionToSettle(page: Page): Promise<void> {
  await page.evaluate(async () => {
    const maxRounds = 50;
    const nextFrame = () => new Promise<void>((resolve) => requestAnimationFrame(() => resolve()));
    const finiteAnimations = () =>
      document
        .getAnimations()
        .filter((animation) => animation.playState !== "paused" && animation.playState !== "finished")
        .filter((animation) => animation.effect?.getComputedTiming().iterations !== Infinity);
    const activeViewTransition = () => (document as Document & { activeViewTransition?: ViewTransition | null }).activeViewTransition ?? null;

    for (let round = 0; round < maxRounds; round += 1) {
      await activeViewTransition()?.finished.catch(() => undefined);
      await Promise.all(finiteAnimations().map((animation) => animation.finished.catch(() => undefined)));
      await nextFrame();
      await nextFrame();
      if (!activeViewTransition() && finiteAnimations().length === 0) {
        return;
      }
    }
  });
}
