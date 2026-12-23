import { describe, expect, it } from "vitest";
import type { SyntaxSegment } from "./SyntaxSegment";
import { loadGrammarForPath, tokenizeText } from "./syntaxHighlighter";

async function highlight(path: string, text: string): Promise<SyntaxSegment[][]> {
  const loaded = await loadGrammarForPath(path);
  if (!loaded) {
    throw new Error(`No grammar for ${path}`);
  }

  return tokenizeText(loaded.grammar, text);
}

function toneOf(lines: SyntaxSegment[][], text: string): string | null | undefined {
  return lines.flat().find((segment) => segment.text.trim() === text)?.tone;
}

describe("syntax highlighter", () => {
  it("colours_typescript_like_an_editor", async () => {
    const lines = await highlight(
      "src/session.ts",
      ["// Refresh the session", "export async function refresh(token: string): Promise<Session> {", '  return fetch("/api", { retries: 3 });', "}"].join("\n")
    );

    expect(toneOf(lines, "// Refresh the session")).toBe("comment");
    expect(toneOf(lines, "export")).toBe("keyword");
    expect(toneOf(lines, "refresh")).toBe("function");
    expect(toneOf(lines, "string")).toBe("type");
    expect(toneOf(lines, "Session")).toBe("type");
    expect(toneOf(lines, "fetch")).toBe("function");
    expect(toneOf(lines, '"/api"')).toBe("string");
    expect(toneOf(lines, "3")).toBe("number");
    expect(toneOf(lines, "{")).toBe("punctuation");
  });

  it("colours_csharp", async () => {
    const lines = await highlight("Program.cs", ["using System;", "public sealed class Worker : IWorker", "{", "    public int Run() => Compute(42);", "}"].join("\n"));

    expect(toneOf(lines, "using")).toBe("keyword");
    expect(toneOf(lines, "Worker")).toBe("type");
    expect(toneOf(lines, "IWorker")).toBe("type");
    expect(toneOf(lines, "Compute")).toBe("function");
    expect(toneOf(lines, "42")).toBe("number");
  });

  it("colours_json_keys_and_markdown_headings", async () => {
    const json = await highlight("package.json", '{ "name": "laneforge", "private": true }');
    expect(toneOf(json, '"name"')).toBe("function");
    expect(toneOf(json, '"laneforge"')).toBe("string");
    expect(toneOf(json, "true")).toBe("number");

    const markdown = await highlight("README.md", "# Laneforge\n\nRun `pnpm dev`.");
    expect(markdown[0].every((segment) => segment.tone === "heading")).toBe(true);
    expect(toneOf(markdown, "pnpm dev")).toBe("string");
  });

  it("keeps_multi_line_comments_across_lines", async () => {
    const lines = await highlight("a.ts", "/*\n still a comment\n*/\nconst x = 1;");

    expect(toneOf(lines, "still a comment")).toBe("comment");
    expect(toneOf(lines, "const")).toBe("keyword");
  });
});
