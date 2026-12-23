import { describe, expect, it } from "vitest";
import { markdownToPlainText, plainPreview } from "./plainText";

describe("plainText", () => {
  it("plain_preview_should_strip_inline_markdown_into_one_line", () => {
    expect(plainPreview("**Fix** the `token` refresh")).toBe("Fix the token refresh");
    expect(plainPreview("## Summary\n\nI *really* ~~broke~~ [fixed](https://x.dev) it\n\n- one\n- [ ] two\n1. three")).toBe("Summary I really broke fixed it one two three");
  });

  it("plain_preview_should_keep_identifiers_and_code_span_content_untouched", () => {
    expect(plainPreview("Rename `__init__` and snake_case_name to **new_name**")).toBe("Rename __init__ and snake_case_name to new_name");
    expect(plainPreview("2 * 3 * 4 is not italic")).toBe("2 * 3 * 4 is not italic");
  });

  it("markdown_to_plain_text_should_drop_fences_rules_and_table_dividers_but_keep_lines", () => {
    const markdown = "# Title #\n\n> quoted **text**\n\n---\n\n```ts\nconst a = **b**;\n```\n\n| a | b |\n|---|:-:|\n| 1 | 2 |\n\n![diagram](x.png) <br/> \\*literal\\*";
    expect(markdownToPlainText(markdown)).toBe("Title\n\nquoted text\n\nconst a = **b**;\n\na  b\n1  2\n\ndiagram  *literal*");
  });
});
