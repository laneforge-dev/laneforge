import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { SettingsRow } from "./SettingsRow";

describe("SettingsRow", () => {
  it("info_should_show_the_effect_text_on_hover", async () => {
    render(<SettingsRow label="Editor" info="The program that opens files." />);

    expect(screen.queryByText("The program that opens files.")).not.toBeInTheDocument();
    await userEvent.hover(screen.getByRole("button", { name: "About Editor" }));

    expect(await screen.findByRole("tooltip")).toHaveTextContent("The program that opens files.");
  });

  it("warning_should_render_next_to_a_warning_icon", () => {
    const { container } = render(<SettingsRow label="Editor" warning="No editor found." />);

    expect(screen.getByText("No editor found.")).toBeInTheDocument();
    expect(container.querySelector('[data-tone="warning"]')).not.toBeNull();
  });
});
