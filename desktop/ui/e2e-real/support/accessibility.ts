import AxeBuilder from "@axe-core/playwright";
import { expect, type Locator, type Page } from "@playwright/test";

export interface AccessibilityOptions {
  include?: string | Locator;
  exclude?: string[];
  disableRules?: string[];
}

export async function expectAccessible(page: Page, options: AccessibilityOptions = {}): Promise<void> {
  let builder = new AxeBuilder({ page }).withTags(["wcag2a", "wcag2aa", "wcag21a", "wcag21aa"]);
  if (typeof options.include === "string") {
    builder = builder.include(options.include);
  } else if (options.include) {
    const handle = await options.include.elementHandle();
    const selector = await handle?.evaluate((element) => {
      const id = element.id || `axe-${Math.random().toString(36).slice(2)}`;
      element.id = id;
      return `#${CSS.escape(id)}`;
    });
    if (selector) {
      builder = builder.include(selector);
    }
  }
  for (const selector of options.exclude ?? []) {
    builder = builder.exclude(selector);
  }
  if (options.disableRules?.length) {
    builder = builder.disableRules(options.disableRules);
  }

  const { violations } = await builder.analyze();
  const summary = violations.map(
    (violation) => `${violation.id} (${violation.impact}): ${violation.help}\n${violation.nodes.map((node) => `    ${node.target.join(" ")}`).join("\n")}`
  );
  expect(summary, "accessibility violations").toEqual([]);
}
