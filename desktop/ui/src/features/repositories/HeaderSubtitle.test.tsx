import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import { HeaderSubtitle } from "./HeaderSubtitle";

describe("HeaderSubtitle", () => {
  it("shows_the_full_text_in_a_tooltip_when_the_shown_text_is_shortened", async () => {
    render(
      <TooltipProvider delayDuration={0}>
        <HeaderSubtitle text="…/seed-repos/web-app · main" fullText="/Users/someone/code/seed-repos/web-app · main" />
      </TooltipProvider>
    );

    await userEvent.hover(screen.getByText("…/seed-repos/web-app · main"));

    expect(await screen.findByRole("tooltip")).toHaveTextContent("/Users/someone/code/seed-repos/web-app · main");
  });
});
