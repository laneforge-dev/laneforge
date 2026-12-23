import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { RailItemMenu } from "./RailItemMenu";

describe("RailItemMenu", () => {
  it("names_the_menu_without_labelling_a_hidden_trigger", async () => {
    render(
      <RailItemMenu label="api" items={[{ label: "Remove", onSelect: vi.fn() }]}>
        <p>api</p>
      </RailItemMenu>
    );

    fireEvent.contextMenu(screen.getByText("api"));

    expect(await screen.findByRole("menu", { name: "More actions for api" })).toBeInTheDocument();
    expect(document.querySelector("[aria-hidden=true][aria-label]")).toBeNull();
  });
});
