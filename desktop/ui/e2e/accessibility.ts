import AxeBuilder from "@axe-core/playwright";
import type { Page } from "@playwright/test";
import { waitForMotionToSettle } from "./motion";

export class SettledAxeBuilder extends AxeBuilder {
  private readonly settledPage: Page;

  constructor(options: ConstructorParameters<typeof AxeBuilder>[0]) {
    super(options);
    this.settledPage = options.page;
  }

  override async analyze(): ReturnType<AxeBuilder["analyze"]> {
    await waitForMotionToSettle(this.settledPage);
    return super.analyze();
  }
}
