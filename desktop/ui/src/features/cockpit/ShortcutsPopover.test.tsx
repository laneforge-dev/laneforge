import { render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { SearchField } from "../../components/SearchField";
import { ShortcutsPopover } from "./ShortcutsPopover";

describe("shortcut labels", () => {
  afterEach(() => vi.restoreAllMocks());

  it("shortcut_labels_should_use_ctrl_on_windows", () => {
    vi.spyOn(navigator, "userAgent", "get").mockReturnValue("Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
    render(
      <>
        <ShortcutsPopover />
        <SearchField value="" onChange={() => {}} />
      </>
    );

    expect(screen.getByText("Ctrl+1–9")).toBeTruthy();
    expect(screen.getByText("Ctrl+F")).toBeTruthy();
    expect(screen.queryByText(/⌘/)).toBeNull();
  });

  it("shortcut_labels_should_use_symbols_on_macos", () => {
    vi.spyOn(navigator, "userAgent", "get").mockReturnValue("Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7)");
    render(
      <>
        <ShortcutsPopover />
        <SearchField value="" onChange={() => {}} />
      </>
    );

    expect(screen.getByText("⌘1–9")).toBeTruthy();
    expect(screen.getByText("⌘F")).toBeTruthy();
  });
});
