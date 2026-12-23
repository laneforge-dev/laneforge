import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import { AgentModeChip } from "./AgentModeChip";

function renderChip(onChange = vi.fn()) {
  render(
    <TooltipProvider>
      <AgentModeChip agent="Claude" agentId="claude-code" mode="default" onChange={onChange} onReturnFocus={() => screen.getByRole("textbox").focus()} />
      <textarea aria-label="Message" />
    </TooltipProvider>
  );
  return screen.getByRole("button", { name: "Ask before edits" });
}

describe("AgentModeChip", () => {
  it("moves_focus_to_the_composer_after_a_mode_is_chosen", async () => {
    const onChange = vi.fn();
    const chip = renderChip(onChange);

    await userEvent.click(chip);
    await userEvent.click(await screen.findByRole("menuitem", { name: /Plan only/ }));

    expect(onChange).toHaveBeenCalledWith("plan");
    await waitFor(() => expect(screen.getByRole("textbox")).toHaveFocus());
  });

  it("keeps_focus_on_the_chip_when_the_menu_closes_without_a_choice", async () => {
    const chip = renderChip();

    await userEvent.click(chip);
    await screen.findByRole("menu");
    await userEvent.keyboard("{Escape}");

    await waitFor(() => expect(chip).toHaveFocus());
  });
});
