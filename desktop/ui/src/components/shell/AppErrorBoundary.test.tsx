import { fireEvent, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { AppErrorBoundary } from "./AppErrorBoundary";

let shouldThrow = true;

function Fragile() {
  if (shouldThrow) {
    throw new Error("boom");
  }
  return <p>Recovered</p>;
}

describe("AppErrorBoundary", () => {
  beforeEach(() => {
    shouldThrow = true;
    window.location.hash = "#/tasks";
    vi.spyOn(console, "error").mockImplementation(() => undefined);
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it("render_should_show_fallback_when_child_throws", () => {
    render(
      <AppErrorBoundary>
        <Fragile />
      </AppErrorBoundary>
    );

    expect(screen.getByRole("heading", { name: "Something went wrong" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Reload" })).toBeInTheDocument();
  });

  it("goHome_should_navigate_home_and_render_children_again", () => {
    render(
      <AppErrorBoundary>
        <Fragile />
      </AppErrorBoundary>
    );

    shouldThrow = false;
    fireEvent.click(screen.getByRole("button", { name: "Go home" }));

    expect(window.location.hash).toBe("#/home");
    expect(screen.getByText("Recovered")).toBeInTheDocument();
  });

  it("reload_should_reload_the_window", () => {
    const reload = vi.fn();
    vi.spyOn(window, "location", "get").mockReturnValue({ ...window.location, reload });
    render(
      <AppErrorBoundary>
        <Fragile />
      </AppErrorBoundary>
    );

    fireEvent.click(screen.getByRole("button", { name: "Reload" }));

    expect(reload).toHaveBeenCalledOnce();
  });
});
