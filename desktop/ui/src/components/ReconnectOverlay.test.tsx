import { act, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { ApiClient } from "../api/apiClient";
import { hostStore } from "../state/stores";
import { ReconnectOverlay, reconnectOverlayDelayMs, useReconnecting } from "./ReconnectOverlay";

function Shell() {
  const reconnecting = useReconnecting();
  return (
    <>
      <div data-testid="app" inert={reconnecting}>
        <button type="button">Behind</button>
      </div>
      {reconnecting && <ReconnectOverlay />}
    </>
  );
}

function setStream(streamConnected: boolean) {
  act(() => hostStore.set({ kind: "connected", client: {} as ApiClient, streamConnected }));
}

describe("ReconnectOverlay", () => {
  beforeEach(() => {
    vi.useFakeTimers();
    setStream(true);
  });

  afterEach(() => {
    vi.useRealTimers();
    hostStore.set({ kind: "starting" });
  });

  it("waits_before_covering_the_window_so_short_drops_do_not_flash", () => {
    render(<Shell />);
    setStream(false);

    act(() => vi.advanceTimersByTime(reconnectOverlayDelayMs - 1));
    expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument();

    setStream(true);
    act(() => vi.advanceTimersByTime(reconnectOverlayDelayMs));
    expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument();
  });

  it("covers_the_window_and_blocks_the_app_until_the_stream_is_back", () => {
    render(<Shell />);
    setStream(false);
    act(() => vi.advanceTimersByTime(reconnectOverlayDelayMs));

    const dialog = screen.getByRole("alertdialog", { name: "Reconnecting to Laneforge…" });
    expect(dialog).toHaveAccessibleDescription("Your agents keep running. This usually takes a few seconds.");
    expect(dialog).toHaveFocus();
    expect(screen.getByTestId("app")).toHaveAttribute("inert");

    setStream(true);
    expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument();
    expect(screen.getByTestId("app")).not.toHaveAttribute("inert");
  });
});
