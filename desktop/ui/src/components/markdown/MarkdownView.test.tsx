import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { MarkdownView } from "./MarkdownView";

const text = "Intro\n- [x] one\n- [ ] two\n- [x] three";

function states() {
  return screen.getAllByRole("checkbox").map((box) => box.getAttribute("aria-checked"));
}

describe("MarkdownView", () => {
  it("keeps_item_states_across_rerenders", () => {
    const { rerender } = render(<MarkdownView text={text} onCheck={vi.fn()} />);
    rerender(<MarkdownView text={text} onCheck={vi.fn()} />);
    rerender(<MarkdownView text={text} onCheck={vi.fn()} />);

    expect(states()).toEqual(["true", "false", "true"]);
  });

  it("reports_the_clicked_item_index", () => {
    const onCheck = vi.fn();
    const { rerender } = render(<MarkdownView text={text} onCheck={onCheck} />);
    rerender(<MarkdownView text={text} onCheck={onCheck} />);

    fireEvent.click(screen.getByRole("checkbox", { name: "Checklist item 2" }));

    expect(onCheck).toHaveBeenCalledWith(1, true);
  });
});
