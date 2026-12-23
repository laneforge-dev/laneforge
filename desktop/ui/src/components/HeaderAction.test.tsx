import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import { HeaderAction, shortcutHintText } from "./HeaderAction";

describe("shortcutHintText", () => {
  it.each([
    [["Ctrl", "Shift", "I"], "Ctrl+Shift+I"],
    [["Ctrl", "Alt", "B"], "Ctrl+Alt+B"],
    [["⌥", "⇧", "⌘", "S"], "⌥⇧⌘S"],
    [["⇧", "⌫"], "⇧⌫"],
    [["?"], "?"],
    [["G", "R"], "GR"]
  ])("renders_%j_as_%s", (keys, text) => {
    expect(shortcutHintText(keys)).toBe(text);
  });
});

describe("HeaderAction", () => {
  it("renders_ghost_without_the_primary_marker_by_default", () => {
    render(<TooltipProvider><HeaderAction label="Search" icon={<span />} /></TooltipProvider>);
    const button = screen.getByRole("button", { name: "Search" });
    expect(button).toHaveAttribute("data-variant", "ghost");
    expect(button).not.toHaveAttribute("data-header-primary");
  });

  it("renders_outlined_with_the_primary_marker_when_primary", () => {
    render(<TooltipProvider><HeaderAction primary label="New lane" icon={<span />} /></TooltipProvider>);
    const button = screen.getByRole("button", { name: "New lane" });
    expect(button).toHaveAttribute("data-variant", "outline");
    expect(button).toHaveAttribute("data-header-primary", "");
  });
});
