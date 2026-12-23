import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { MarkdownText } from "./MarkdownText";

describe("MarkdownText", () => {
  it("render_should_turn_markdown_into_table_bold_and_code_block", () => {
    const { container } = render(
      <MarkdownText
        text={["**Upsides**", "", "| Point | Why |", "|---|---|", "| Keys stay local | Compliance |", "", "```", "Team A ──sync──▶ Hub", "```"].join("\n")}
      />
    );

    expect(screen.getByText("Upsides").tagName).toBe("STRONG");
    expect(screen.getByRole("table")).toBeInTheDocument();
    expect(screen.getByRole("columnheader", { name: "Why" })).toBeInTheDocument();
    expect(screen.getByRole("cell", { name: "Keys stay local" })).toBeInTheDocument();
    expect(container.querySelector("pre code")?.textContent).toBe("Team A ──sync──▶ Hub\n");
    expect(container.textContent).not.toContain("**");
  });

  it("render_should_show_links_as_text_with_address_and_skip_raw_html", () => {
    const { container } = render(
      <MarkdownText text={'See [the docs](https://example.com/docs) <img src=x onerror="alert(1)"> <b>bold</b>'} />
    );

    const link = screen.getByText("the docs");
    expect(link.tagName).toBe("SPAN");
    expect(link).toHaveAttribute("title", "https://example.com/docs");
    expect(container.querySelector("a, img, b")).toBeNull();
  });
});
