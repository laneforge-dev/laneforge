import { act, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { hostStore } from "../../state/stores";

const connection = vi.hoisted(() => ({
  get: vi.fn(),
  exited: null as ((code: number | null) => void) | null,
  restart: vi.fn(),
  quit: vi.fn()
}));
const load = vi.hoisted(() => vi.fn());
const stream = vi.hoisted(() => ({ disconnect: vi.fn(), onConnectionChange: null as ((connected: boolean) => void) | null }));

vi.mock("../../api/hostConnection", () => ({
  isTauri: () => true,
  getHostConnection: connection.get,
  onHostReady: () => Promise.resolve(() => undefined),
  onHostExited: (handler: (code: number | null) => void) => {
    connection.exited = handler;
    return Promise.resolve(() => undefined);
  },
  restartApp: connection.restart,
  quitApp: connection.quit
}));
vi.mock("../../state/actions", () => ({ loadInitialData: load }));
vi.mock("../../api/eventStream", () => ({
  connectEventStream: (_client: unknown, handlers: { onConnectionChange: (connected: boolean) => void }) => {
    stream.onConnectionChange = handlers.onConnectionChange;
    return stream.disconnect;
  }
}));

const { HostGate } = await import("./HostGate");
const ignoreServerEvent = () => undefined;

function renderGate() {
  return render(
    <HostGate onServerEvent={ignoreServerEvent}>
      <p>App</p>
    </HostGate>
  );
}

describe("HostGate", () => {
  beforeEach(() => {
    hostStore.set({ kind: "starting" });
    connection.get.mockReset();
    connection.restart.mockReset();
    connection.quit.mockReset();
    stream.disconnect.mockReset();
    load.mockReset();
  });

  afterEach(() => {
    hostStore.set({ kind: "starting" });
  });

  it("shows_a_translated_error_with_retry_and_quit_when_the_connection_cannot_be_read", async () => {
    connection.get.mockRejectedValueOnce(new Error("invoke failed: raw"));
    vi.spyOn(console, "error").mockImplementation(() => undefined);
    renderGate();

    expect(await screen.findByRole("alert")).toHaveTextContent("Laneforge could not load");
    expect(screen.queryByText(/raw/)).not.toBeInTheDocument();

    connection.get.mockResolvedValueOnce({ port: 1, token: "t" });
    load.mockResolvedValueOnce(undefined);
    await userEvent.click(screen.getByRole("button", { name: "Try again" }));

    expect(await screen.findByText("App")).toBeInTheDocument();
  });

  it("stops_the_stream_and_offers_a_restart_when_the_host_exits", async () => {
    connection.get.mockResolvedValueOnce({ port: 1, token: "t" });
    load.mockResolvedValueOnce(undefined);
    renderGate();
    await screen.findByText("App");

    act(() => connection.exited?.(3));

    expect(stream.disconnect).toHaveBeenCalled();
    expect(screen.getByRole("alert")).toHaveTextContent("Laneforge stopped unexpectedly. Restart Laneforge to continue.");
    await userEvent.click(screen.getByRole("button", { name: "Restart Laneforge" }));
    expect(connection.restart).toHaveBeenCalled();
    await userEvent.click(screen.getByRole("button", { name: "Quit" }));
    expect(connection.quit).toHaveBeenCalled();
  });

  it("does_not_report_a_disconnect_before_the_stream_connected_once", async () => {
    connection.get.mockResolvedValueOnce({ port: 1, token: "t" });
    load.mockResolvedValueOnce(undefined);
    renderGate();
    await screen.findByText("App");

    act(() => stream.onConnectionChange?.(false));
    expect(hostStore.get()).toMatchObject({ streamConnected: null });

    act(() => stream.onConnectionChange?.(true));
    act(() => stream.onConnectionChange?.(false));
    expect(hostStore.get()).toMatchObject({ streamConnected: false });
  });
});
