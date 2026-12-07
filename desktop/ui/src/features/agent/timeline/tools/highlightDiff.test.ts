import { describe, expect, it } from "vitest";
import type { DiffLine } from "./DiffLine";
import { highlightDiff, segmentLine, syntaxTone } from "./highlightDiff";
import type { SyntaxToken } from "./SyntaxToken";

function line(kind: DiffLine["kind"], text: string): DiffLine {
  return { kind, text, oldNumber: null, newNumber: null };
}

function wordTokens(text: string): SyntaxToken[][] {
  return text.split("\n").map((row) => {
    const tokens: SyntaxToken[] = [];
    for (const match of row.matchAll(/\S+|\s+/g)) {
      const word = match[0];
      const type = word === "const" ? "keyword.ts" : /^\d+$/.test(word) ? "number.ts" : /^"/.test(word) ? "string.ts" : "identifier.ts";
      tokens.push({ offset: match.index, type });
    }
    return tokens;
  });
}

describe("syntaxTone", () => {
  it("maps_monaco_token_types_like_the_diff_theme", () => {
    expect(syntaxTone("keyword.ts")).toBe("keyword");
    expect(syntaxTone("type.identifier.ts")).toBe("type");
    expect(syntaxTone("string.escape.json")).toBe("string");
    expect(syntaxTone("number.float")).toBe("number");
    expect(syntaxTone("comment.doc.ts")).toBe("comment");
    expect(syntaxTone("identifier.ts")).toBeNull();
    expect(syntaxTone("")).toBeNull();
  });
});

describe("segmentLine", () => {
  it("merges_neighbouring_tokens_with_the_same_tone", () => {
    const text = "const a = 1";
    expect(segmentLine(text, wordTokens(text)[0])).toEqual([
      { text: "const", tone: "keyword" },
      { text: " a = ", tone: null },
      { text: "1", tone: "number" }
    ]);
  });

  it("keeps_plain_text_without_tokens", () => {
    expect(segmentLine("abc", [])).toEqual([{ text: "abc", tone: null }]);
  });
});

describe("highlightDiff", () => {
  it("tokenizes_old_and_new_sides_separately", () => {
    const calls: string[] = [];
    const lines = [line("context", "const a = 1"), line("remove", "x 2"), line("add", "const y"), line("gap", "@@")];
    const segments = highlightDiff(lines, (text) => {
      calls.push(text);
      return wordTokens(text);
    });

    expect(calls).toEqual(["const a = 1\nx 2", "const a = 1\nconst y"]);
    expect(segments[1]).toEqual([
      { text: "x ", tone: null },
      { text: "2", tone: "number" }
    ]);
    expect(segments[2][0]).toEqual({ text: "const", tone: "keyword" });
    expect(segments[3]).toEqual([{ text: "@@", tone: null }]);
  });
});
