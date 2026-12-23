import { beforeEach, describe, expect, it, vi } from "vitest";
import { session, snapshot } from "../test/fixtures";
import {
  initialLoads,
  registerAgentChanged,
  registerAgentForgotten,
  registerInitialLoad,
  registerRadarChanged,
  registerResync,
  registerSnapshotRefresh,
  runAgentChanged,
  runAgentForgotten,
  runRadarChanged,
  runResync,
  runSnapshotRefresh
} from "./serverEvents";

const failure = new Error("broken");

function fail(): never {
  throw failure;
}

describe("server event hooks", () => {
  const logged = vi.spyOn(console, "error");

  beforeEach(() => {
    logged.mockReset().mockImplementation(() => undefined);
  });

  it("registers_a_resync_handler_once", () => {
    const handler = vi.fn();
    registerResync(handler);
    registerResync(handler);

    runResync();

    expect(handler).toHaveBeenCalledTimes(1);
  });

  it.each([
    { name: "Resync", register: registerResync, run: runResync },
    { name: "Snapshot refresh", register: registerSnapshotRefresh, run: runSnapshotRefresh },
    { name: "Agent forgotten", register: registerAgentForgotten, run: () => runAgentForgotten("agent-1") },
    { name: "Agent changed", register: registerAgentChanged, run: () => runAgentChanged(undefined, session()) },
    { name: "Radar changed", register: registerRadarChanged, run: () => runRadarChanged(undefined, snapshot()) }
  ])("$name logs_a_throwing_hook_and_still_runs_the_next", ({ name, register, run }) => {
    const next = vi.fn(() => Promise.resolve());
    register(fail);
    register(next);

    expect(run).not.toThrow();

    expect(logged).toHaveBeenCalledWith(`${name} hook failed`, failure);
    expect(next).toHaveBeenCalledTimes(1);
  });

  it("logs_a_snapshot_refresh_that_rejects", async () => {
    const rejection = new Error("offline");
    registerSnapshotRefresh(() => Promise.reject(rejection));

    runSnapshotRefresh();

    await vi.waitFor(() => expect(logged).toHaveBeenCalledWith("Snapshot refresh hook failed", rejection));
  });

  it("reports_a_throwing_initial_loader_as_a_rejection_and_still_runs_the_next", async () => {
    const next = vi.fn(() => Promise.resolve());
    registerInitialLoad(fail);
    registerInitialLoad(next);

    const results = await Promise.allSettled(initialLoads());

    expect(results).toContainEqual({ status: "rejected", reason: failure });
    expect(next).toHaveBeenCalledTimes(1);
  });
});
