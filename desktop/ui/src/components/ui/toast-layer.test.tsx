import { render } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { Dialog, DialogContent, DialogDescription, DialogTitle } from "./dialog";
import { openModalCountStore } from "./toast-layer";

function TestDialog({ open }: { open: boolean }) {
  return (
    <Dialog open={open}>
      <DialogContent>
        <DialogTitle>Title</DialogTitle>
        <DialogDescription>Description</DialogDescription>
      </DialogContent>
    </Dialog>
  );
}

describe("open modal count", () => {
  it("counts only dialogs that are open", () => {
    const { rerender, unmount } = render(
      <>
        <TestDialog open={false} />
        <TestDialog open={false} />
      </>
    );
    expect(openModalCountStore.get()).toBe(0);

    rerender(
      <>
        <TestDialog open />
        <TestDialog open={false} />
      </>
    );
    expect(openModalCountStore.get()).toBe(1);

    unmount();
    expect(openModalCountStore.get()).toBe(0);
  });
});
