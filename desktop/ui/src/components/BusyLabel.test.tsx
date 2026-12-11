import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { BusyLabel } from "./BusyLabel";

function renderButton(busy: boolean) {
  return render(
    <button type="button">
      <BusyLabel busy={busy} label="Commit and merge" busyLabel="Working…" />
    </button>
  );
}

describe("BusyLabel", () => {
  it("idle_button_should_be_named_by_its_label_and_keep_the_busy_label_hidden", () => {
    renderButton(false);

    expect(screen.getByRole("button", { name: "Commit and merge" })).toBeInTheDocument();
    expect(screen.getByText("Working…")).toHaveAttribute("aria-hidden", "true");
    expect(screen.getByText("Working…")).toHaveClass("invisible");
  });

  it("busy_button_should_be_named_by_the_busy_label_and_keep_the_idle_label_in_its_layout", () => {
    renderButton(true);

    expect(screen.getByRole("button", { name: "Working…" })).toBeInTheDocument();
    const idle = screen.getByText("Commit and merge");
    expect(idle).toHaveAttribute("aria-hidden", "true");
    expect(idle).toHaveClass("invisible");
  });
});
