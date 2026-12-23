import { describe, expect, it, vi } from "vitest";
import { fireEvent, render } from "@testing-library/react";
import { usePageShortcut, type PageShortcut } from "./usePageShortcut";

function Probe({ shortcut, run, enabled }: { shortcut: PageShortcut; run: () => void; enabled?: boolean }) {
  usePageShortcut(shortcut, run, enabled);
  return <input aria-label="field" />;
}

describe("usePageShortcut", () => {
  it("runs_on_the_plain_key", () => {
    const run = vi.fn();
    render(<Probe shortcut={{ key: "e" }} run={run} />);

    fireEvent.keyDown(window, { key: "e" });

    expect(run).toHaveBeenCalledTimes(1);
  });

  it("needs_shift_when_asked_and_ignores_modifiers", () => {
    const run = vi.fn();
    render(<Probe shortcut={{ key: "Backspace", shift: true }} run={run} />);

    fireEvent.keyDown(window, { key: "Backspace" });
    fireEvent.keyDown(window, { key: "Backspace", shiftKey: true, metaKey: true });
    fireEvent.keyDown(window, { key: "Backspace", shiftKey: true });

    expect(run).toHaveBeenCalledTimes(1);
  });

  it("ignores_typing_and_disabled_state", () => {
    const run = vi.fn();
    const { getByLabelText, rerender } = render(<Probe shortcut={{ key: "e" }} run={run} />);

    fireEvent.keyDown(getByLabelText("field"), { key: "e" });
    rerender(<Probe shortcut={{ key: "e" }} run={run} enabled={false} />);
    fireEvent.keyDown(window, { key: "e" });

    expect(run).not.toHaveBeenCalled();
  });
});
