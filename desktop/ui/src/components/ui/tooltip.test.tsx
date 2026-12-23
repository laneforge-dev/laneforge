import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { Dialog, DialogContent, DialogDescription, DialogTitle } from "./dialog";
import { Tooltip, TooltipContent, TooltipTrigger } from "./tooltip";

describe("Tooltip", () => {
  it("one_escape_closes_the_tooltip_and_the_dialog_below_it", async () => {
    const onOpenChange = vi.fn();
    render(
      <Dialog open onOpenChange={onOpenChange}>
        <DialogContent>
          <DialogTitle>Help</DialogTitle>
          <DialogDescription>Commands</DialogDescription>
          <Tooltip defaultOpen>
            <TooltipTrigger>Copy</TooltipTrigger>
            <TooltipContent>Copy the command</TooltipContent>
          </Tooltip>
        </DialogContent>
      </Dialog>
    );
    expect(await screen.findByRole("tooltip")).toBeInTheDocument();

    await userEvent.keyboard("{Escape}");

    await waitFor(() => expect(onOpenChange).toHaveBeenCalledWith(false));
    expect(screen.queryByRole("tooltip")).not.toBeInTheDocument();
  });

  it("escape_without_a_layer_below_only_closes_the_tooltip", async () => {
    const onKeyDown = vi.fn();
    document.addEventListener("keydown", onKeyDown);
    render(
      <Tooltip defaultOpen>
        <TooltipTrigger>Copy</TooltipTrigger>
        <TooltipContent>Copy the command</TooltipContent>
      </Tooltip>
    );
    expect(await screen.findByRole("tooltip")).toBeInTheDocument();

    await userEvent.keyboard("{Escape}");
    await new Promise((resolve) => requestAnimationFrame(() => requestAnimationFrame(resolve)));

    expect(screen.queryByRole("tooltip")).not.toBeInTheDocument();
    expect(onKeyDown).toHaveBeenCalledTimes(1);
    document.removeEventListener("keydown", onKeyDown);
  });
});
