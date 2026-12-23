import { fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { ClampedPreview } from "./ClampedPreview";

function withContentHeight(height: number) {
  vi.spyOn(HTMLElement.prototype, "scrollHeight", "get").mockReturnValue(height);
}

describe("ClampedPreview", () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it("clamps_long_content_and_expands_it_in_place", () => {
    withContentHeight(400);
    render(
      <ClampedPreview maxHeight={120} moreLabel="Show more">
        <p>Long response</p>
      </ClampedPreview>
    );

    const body = screen.getByText("Long response").parentElement!;
    expect(body).toHaveAttribute("data-clamped");
    expect(body).toHaveStyle({ maxHeight: "120px" });

    fireEvent.click(screen.getByRole("button", { name: "Show more" }));

    expect(body).not.toHaveAttribute("data-clamped");
    expect(screen.getByRole("button", { name: "Show less" })).toHaveAttribute("aria-expanded", "true");
  });

  it("shows_short_content_without_a_toggle", () => {
    withContentHeight(80);
    render(
      <ClampedPreview maxHeight={120} moreLabel="Show more">
        <p>Short response</p>
      </ClampedPreview>
    );

    expect(screen.getByText("Short response").parentElement).not.toHaveAttribute("data-clamped");
    expect(screen.queryByRole("button")).not.toBeInTheDocument();
  });
});
