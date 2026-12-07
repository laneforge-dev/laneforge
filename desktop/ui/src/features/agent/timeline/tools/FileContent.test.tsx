import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { FileContent } from "./FileContent";
import { loadSyntaxTokenizer } from "@/features/syntax/loadSyntaxTokenizer";

describe("FileContent", () => {
  it("colours_code_lines_and_keeps_notes_plain", async () => {
    const tokenize = vi.fn((text: string) =>
      text
        .split("\n")
        .map((row) => (row.startsWith("const") ? [{ text: "const", tone: "keyword" as const }, { text: row.slice(5), tone: null }] : [{ text: row, tone: null }]))
    );
    vi.mocked(loadSyntaxTokenizer).mockResolvedValueOnce(tokenize);

    render(<FileContent text={"   12\tconst a = 1;\n   13\tlet b;\nnote"} path="src/a.ts" label="File content" />);

    const keyword = await screen.findByText("const");
    expect(keyword).toHaveAttribute("data-syntax", "keyword");
    expect(tokenize).toHaveBeenCalledWith("const a = 1;\nlet b;");
    expect(screen.getByRole("group", { name: "File content" })).toHaveTextContent("12const a = 1;13let b;note");
  });
});
