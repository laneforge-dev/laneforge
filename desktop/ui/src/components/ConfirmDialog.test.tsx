import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { useState } from "react";
import { describe, expect, it } from "vitest";
import { Button } from "@/components/ui/button";
import { ConfirmDialog } from "./ConfirmDialog";

function Opener({ blurBeforeOpening }: { blurBeforeOpening: boolean }) {
  const [open, setOpen] = useState(false);
  return (
    <>
      <Button
        onClick={(event) => {
          if (blurBeforeOpening) {
            event.currentTarget.blur();
          }
          setTimeout(() => setOpen(true), 0);
        }}
      >
        Add repository
      </Button>
      <ConfirmDialog open={open} title="Initialize Git here?" body="Body" confirmLabel="Initialize" onConfirm={() => setOpen(false)} onCancel={() => setOpen(false)} />
    </>
  );
}

describe("ConfirmDialog", () => {
  it.each([false, true])("returns_focus_to_the_trigger_after_cancel_when_blurred_%s", async (blurBeforeOpening) => {
    render(<Opener blurBeforeOpening={blurBeforeOpening} />);
    const trigger = screen.getByRole("button", { name: "Add repository" });

    trigger.focus();
    await userEvent.keyboard("{Enter}");
    await screen.findByRole("alertdialog");
    await userEvent.keyboard("{Escape}");

    await waitFor(() => expect(trigger).toHaveFocus());
  });

  it("leaves_an_earlier_focused_button_alone_when_a_shortcut_opened_the_dialog", async () => {
    function ShortcutOpener() {
      const [open, setOpen] = useState(false);
      return (
        <>
          <Button>More actions</Button>
          <Button onClick={() => setTimeout(() => setOpen(true), 600)}>Schedule</Button>
          <ConfirmDialog open={open} title="Delete lane?" body="Body" confirmLabel="Delete" onConfirm={() => setOpen(false)} onCancel={() => setOpen(false)} />
        </>
      );
    }
    render(<ShortcutOpener />);
    const earlier = screen.getByRole("button", { name: "More actions" });

    earlier.focus();
    earlier.blur();
    screen.getByRole("button", { name: "Schedule" }).click();
    await screen.findByRole("alertdialog", {}, { timeout: 2000 });
    await userEvent.keyboard("{Escape}");

    await waitFor(() => expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument());
    expect(earlier).not.toHaveFocus();
  });

  it("defaults_buttons_to_type_button", () => {
    render(
      <form>
        <Button>Plain</Button>
        <Button type="submit">Submit</Button>
      </form>
    );

    expect(screen.getByRole("button", { name: "Plain" })).toHaveAttribute("type", "button");
    expect(screen.getByRole("button", { name: "Submit" })).toHaveAttribute("type", "submit");
  });
});
