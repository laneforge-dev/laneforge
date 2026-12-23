import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import type { DiffLine } from "../../../../domain/timeline/tools/DiffLine";
import { InlineDiff } from "./InlineDiff";
import { loadSyntaxTokenizer } from "@/domain/syntax/loadSyntaxTokenizer";

const lines: DiffLine[] = [
  { kind: "add", text: "const added = 1;", oldNumber: null, newNumber: 71 },
  { kind: "add", text: "", oldNumber: null, newNumber: 72 },
  { kind: "context", text: "it();", oldNumber: 71, newNumber: 73 },
  { kind: "remove", text: "old();", oldNumber: 72, newNumber: null }
];

describe("InlineDiff", () => {
  it("colours_tokens_once_the_tokenizer_loads", async () => {
    vi.mocked(loadSyntaxTokenizer).mockResolvedValueOnce((text) =>
      text.split("\n").map((row) => (row.startsWith("const") ? [{ text: "const", tone: "keyword" }, { text: row.slice(5), tone: null }] : [{ text: row, tone: null }]))
    );

    render(<InlineDiff lines={lines} path="src/a.ts" label="Diff of src/a.ts" />);

    const keyword = await screen.findByText("const");
    expect(keyword).toHaveAttribute("data-syntax", "keyword");
    expect(keyword).toHaveClass("text-(--syntax-keyword)");
    expect(loadSyntaxTokenizer).toHaveBeenCalledWith("src/a.ts");
  });

  it("shows_plain_text_without_a_tokenizer", () => {
    render(<InlineDiff lines={lines} path="notes.unknown" label="Diff of notes.unknown" />);

    expect(screen.getByRole("group", { name: "Diff of notes.unknown" })).toHaveTextContent("const added = 1;");
  });

  it("numbers_context_lines_with_the_new_line_number", () => {
    const { container } = render(<InlineDiff lines={lines} path="src/a.ts" label="Diff of src/a.ts" />);

    const numbers = [...container.querySelectorAll("[aria-hidden='true']")].map((cell) => cell.textContent);
    expect(numbers).toEqual(["71", "72", "73", "72"]);
  });
});
