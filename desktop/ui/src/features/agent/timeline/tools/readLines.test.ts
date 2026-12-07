import { describe, expect, it } from "vitest";
import { parseReadOutput } from "./readLines";

describe("parseReadOutput", () => {
  it("splits_claude_line_numbers_from_code", () => {
    expect(parseReadOutput("    9\tconst a = 1;\n   10\t\treturn a;")).toEqual([
      { number: 9, text: "const a = 1;", code: true },
      { number: 10, text: "\treturn a;", code: true }
    ]);
  });

  it("accepts_the_arrow_separator", () => {
    expect(parseReadOutput("  1→# Title")).toEqual([{ number: 1, text: "# Title", code: true }]);
  });

  it("keeps_trailing_notes_out_of_the_code", () => {
    expect(parseReadOutput("1\tx\n\n<system-reminder>note</system-reminder>")).toEqual([
      { number: 1, text: "x", code: true },
      { number: null, text: "", code: false },
      { number: null, text: "<system-reminder>note</system-reminder>", code: false }
    ]);
  });

  it("treats_unnumbered_output_as_plain_code", () => {
    expect(parseReadOutput("# Title\n2\tnot a number")).toEqual([
      { number: null, text: "# Title", code: true },
      { number: null, text: "2\tnot a number", code: true }
    ]);
  });
});
