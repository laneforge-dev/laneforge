import { describe, expect, it } from "vitest";
import { withKeptBlankLines } from "./markdownEditing";

const kept = "\u00a0";

describe("withKeptBlankLines", () => {
  it("keeps_every_blank_line_between_paragraphs_as_its_own_line", () => {
    expect(withKeptBlankLines("one\n\n\n\ntwo")).toBe(`one\n\n${kept}\n${kept}\n${kept}\n\ntwo`);
  });

  it("keeps_a_single_blank_line", () => {
    expect(withKeptBlankLines("one\n\ntwo")).toBe(`one\n\n${kept}\n\ntwo`);
  });

  it("leaves_blank_lines_inside_fenced_code_alone", () => {
    expect(withKeptBlankLines("```\na\n\nb\n```")).toBe("```\na\n\nb\n```");
  });

  it("keeps_leading_and_trailing_blank_lines_and_line_breaks", () => {
    expect(withKeptBlankLines("\n\none\ntwo\n")).toBe(`${kept}\n${kept}\n\none\ntwo\n\n${kept}\n`);
  });
});
