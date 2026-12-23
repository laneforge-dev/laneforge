import { describe, expect, it } from "vitest";
import type { SyntaxSegment } from "@/domain/syntax/SyntaxSegment";
import type { DiffLine } from "../../../../domain/timeline/tools/DiffLine";
import { highlightDiff } from "./highlightDiff";

function line(kind: DiffLine["kind"], text: string): DiffLine {
  return { kind, text, oldNumber: null, newNumber: null };
}

function marked(text: string): SyntaxSegment[][] {
  return text.split("\n").map((row) => [{ text: row, tone: "string" }]);
}

describe("highlightDiff", () => {
  it("tokenizes_old_and_new_sides_separately", () => {
    const calls: string[] = [];
    const lines = [line("context", "const a = 1"), line("remove", "x 2"), line("add", "const y"), line("gap", "@@")];
    const segments = highlightDiff(lines, (text) => {
      calls.push(text);
      return marked(text);
    });

    expect(calls).toEqual(["const a = 1\nx 2", "const a = 1\nconst y"]);
    expect(segments[1]).toEqual([{ text: "x 2", tone: "string" }]);
    expect(segments[2]).toEqual([{ text: "const y", tone: "string" }]);
    expect(segments[3]).toEqual([{ text: "@@", tone: null }]);
  });
});
