import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { useState } from "react";
import { describe, expect, it } from "vitest";
import { Dialog, DialogContent, DialogDescription, DialogTitle } from "@/components/ui/dialog";
import { requestPageHeadingFocus, usePageHeadingFocus } from "./pageHeading";
import { Topbar } from "./Topbar";
import { TooltipProvider } from "@/components/ui/tooltip";

function Page({ dialog = false, route }: { dialog?: boolean; route?: string }) {
  usePageHeadingFocus(route ?? window.location.hash);
  const [open, setOpen] = useState(dialog);
  return (
    <TooltipProvider>
      <main>
        <Topbar title="Repositories" />
        <textarea aria-label="Notes" />
      </main>
      <Dialog open={open} onOpenChange={setOpen}>
        <DialogContent onCloseAutoFocus={(event) => event.preventDefault()}>
          <DialogTitle>Command menu</DialogTitle>
          <DialogDescription>Run a command</DialogDescription>
          <button type="button" onClick={() => setOpen(false)}>
            Run
          </button>
        </DialogContent>
      </Dialog>
    </TooltipProvider>
  );
}

describe("page heading", () => {
  it("moves_focus_to_the_page_heading_on_request", async () => {
    render(<Page />);

    requestPageHeadingFocus();

    await waitFor(() => expect(screen.getByRole("heading", { name: "Repositories" })).toHaveFocus());
  });

  it("moves_focus_to_the_page_heading_when_a_dialog_closes_without_returning_focus", async () => {
    render(<Page dialog />);

    await userEvent.click(screen.getByRole("button", { name: "Run" }));

    await waitFor(() => expect(screen.queryByRole("dialog")).not.toBeInTheDocument());
    await waitFor(() => expect(screen.getByRole("heading", { name: "Repositories" })).toHaveFocus());
  });

  it("leaves_focus_alone_when_something_takes_it_before_the_recovery_runs", async () => {
    const { rerender } = render(<Page route="a" />);

    rerender(<Page route="b" />);
    screen.getByRole("textbox", { name: "Notes" }).focus();
    await new Promise((resolve) => requestAnimationFrame(() => requestAnimationFrame(resolve)));

    expect(screen.getByRole("textbox", { name: "Notes" })).toHaveFocus();
  });
});
