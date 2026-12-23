import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { useState } from "react";
import { describe, expect, it, vi } from "vitest";
import { Popover, PopoverAnchor, PopoverContent } from "@/components/ui/popover";
import { MarkdownEditor } from "./MarkdownEditor";

function Harness({ onEscape, popup = false }: { onEscape?: () => void; popup?: boolean }) {
  const [value, setValue] = useState("Draft");
  const [open, setOpen] = useState(popup);
  return (
    <MarkdownEditor
      label="Description"
      value={value}
      onChange={setValue}
      onEscape={onEscape}
      attachments={
        <Popover open={open} onOpenChange={setOpen}>
          <PopoverAnchor />
          <PopoverContent aria-label="Link popup">Popup</PopoverContent>
        </Popover>
      }
    />
  );
}

describe("MarkdownEditor", () => {
  it("calls_on_escape_from_the_compact_view", async () => {
    const onEscape = vi.fn();
    const outer = vi.fn();
    render(
      <div onKeyDown={outer}>
        <Harness onEscape={onEscape} />
      </div>
    );

    await userEvent.click(screen.getByRole("textbox", { name: "Description" }));
    await userEvent.keyboard("{Escape}");

    expect(onEscape).toHaveBeenCalledTimes(1);
    expect(outer).not.toHaveBeenCalled();
  });

  it("calls_on_escape_from_the_maximized_view_without_returning_to_compact", async () => {
    const onEscape = vi.fn();
    render(<Harness onEscape={onEscape} />);

    await userEvent.click(screen.getByRole("button", { name: "Full screen" }));
    const dialog = await screen.findByRole("dialog");
    expect(dialog).toHaveTextContent("Esc closes the editor");
    await userEvent.keyboard("{Escape}");

    expect(onEscape).toHaveBeenCalledTimes(1);
    expect(screen.getByRole("dialog")).toBeInTheDocument();
  });

  it("returns_to_compact_on_escape_without_a_handler", async () => {
    render(<Harness />);

    await userEvent.click(screen.getByRole("button", { name: "Full screen" }));
    await screen.findByRole("dialog");
    await userEvent.keyboard("{Escape}");

    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
    expect(screen.getByRole("textbox", { name: "Description" })).toBeInTheDocument();
  });

  it("closes_an_open_popup_before_the_editor", async () => {
    const onEscape = vi.fn();
    render(<Harness onEscape={onEscape} popup />);

    expect(await screen.findByText("Popup")).toBeInTheDocument();
    await userEvent.keyboard("{Escape}");

    expect(screen.queryByText("Popup")).not.toBeInTheDocument();
    expect(onEscape).not.toHaveBeenCalled();

    await userEvent.click(screen.getByRole("textbox", { name: "Description" }));
    await userEvent.keyboard("{Escape}");
    expect(onEscape).toHaveBeenCalledTimes(1);
  });
});
