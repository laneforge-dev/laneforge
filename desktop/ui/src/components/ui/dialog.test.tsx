import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { Dialog, DialogContent, DialogDescription, DialogTitle } from "./dialog";

function Stack({ upper }: { upper: boolean }) {
  return (
    <>
      <Dialog open>
        <DialogContent aria-label="Lower">
          <DialogTitle>Lower</DialogTitle>
          <DialogDescription>Lower dialog</DialogDescription>
        </DialogContent>
      </Dialog>
      <Dialog open={upper}>
        <DialogContent aria-label="Upper">
          <DialogTitle>Upper</DialogTitle>
          <DialogDescription>Upper dialog</DialogDescription>
        </DialogContent>
      </Dialog>
    </>
  );
}

function overlays(): Element[] {
  return [...document.querySelectorAll("[data-slot=dialog-overlay]")];
}

describe("Dialog", () => {
  it("gives_a_stacked_dialog_its_own_overlay_and_moves_the_lower_dialog_behind_it", () => {
    const view = render(<Stack upper={false} />);
    const lower = screen.getByRole("dialog", { name: "Lower" });
    expect(lower).not.toHaveAttribute("data-behind");
    expect(overlays()).toHaveLength(1);
    expect(overlays()[0]).not.toHaveAttribute("data-stacked");

    view.rerender(<Stack upper />);

    expect(lower).toHaveAttribute("data-behind", "true");
    expect(screen.getByRole("dialog", { name: "Upper", hidden: true })).not.toHaveAttribute("data-behind");
    expect(overlays()).toHaveLength(2);
    expect(overlays()[0]).not.toHaveAttribute("data-stacked");
    expect(overlays()[1]).toHaveAttribute("data-stacked", "true");

    view.rerender(<Stack upper={false} />);

    expect(screen.getByRole("dialog", { name: "Lower" })).not.toHaveAttribute("data-behind");
  });
});
