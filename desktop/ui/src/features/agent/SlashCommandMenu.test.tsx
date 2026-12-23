import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { SlashCommandMenu } from "./SlashCommandMenu";

describe("SlashCommandMenu", () => {
  it("follows_the_pointer_only_when_it_really_moves", () => {
    const onHover = vi.fn();
    const items = ["/clear", "/model"].map((label) => ({ id: label, label, description: label, pick: vi.fn() }));
    render(<SlashCommandMenu label="Commands" items={items} activeIndex={0} onHover={onHover} />);
    const second = screen.getAllByRole("option")[1];

    fireEvent.mouseOver(second, { screenX: 10, screenY: 10 });
    fireEvent.mouseMove(second, { screenX: 10, screenY: 10 });
    fireEvent.mouseMove(second, { screenX: 10, screenY: 10 });
    expect(onHover).not.toHaveBeenCalled();

    fireEvent.mouseMove(second, { screenX: 12, screenY: 10 });
    expect(onHover).toHaveBeenCalledWith(1);
  });
});
