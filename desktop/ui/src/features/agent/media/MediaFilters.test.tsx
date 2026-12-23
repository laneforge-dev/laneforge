import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import { MediaFilters } from "./MediaFilters";

describe("MediaFilters", () => {
  it("draws_a_radio_marker_on_every_type_choice", async () => {
    render(
      <TooltipProvider>
        <MediaFilters search="" kind={null} sources={[]} onSearch={vi.fn()} onKind={vi.fn()} onToggleSource={vi.fn()} onClear={vi.fn()} />
      </TooltipProvider>
    );

    await userEvent.click(screen.getByRole("button", { name: "Filter" }));

    const radios = await screen.findAllByRole("menuitemradio");
    expect(radios).toHaveLength(3);
    for (const radio of radios) {
      expect(radio).toHaveAttribute("data-radio-marker");
      expect(radio.className).toContain("before:rounded-full");
    }
  });
});
