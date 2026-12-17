import { describe, expect, it } from "vitest";
import { connectFakeHost } from "../test/fakeHost";
import { handleServerEvent } from "./serverEventBridge";

function requestedPaths(fetcher: ReturnType<typeof connectFakeHost>): string[] {
  return fetcher.mock.calls.map(([url]) => new URL(String(url)).pathname);
}

describe("serverEventBridge", () => {
  it("resync_should_reload_sessions_repositories_and_pending_inputs", async () => {
    const fetcher = connectFakeHost({ "GET /api/agents": { body: { sessions: [], next: null } } });

    handleServerEvent({ id: "9", type: "resync", data: "{}" });

    await expect.poll(() => requestedPaths(fetcher)).toEqual(expect.arrayContaining(["/api/agents", "/api/repos", "/api/pending-inputs"]));
  });

  it("ready_should_reload_only_when_the_server_could_not_resume_after_a_reconnect", async () => {
    handleServerEvent({ id: null, type: "ready", data: JSON.stringify({ serverTime: "2026-12-01T00:00:00Z", resumed: false }) });
    const resumed = connectFakeHost({});

    handleServerEvent({ id: null, type: "ready", data: JSON.stringify({ serverTime: "2026-12-01T00:00:01Z", resumed: true }) });
    await new Promise((resolve) => setTimeout(resolve, 0));
    expect(requestedPaths(resumed)).toEqual([]);

    const fresh = connectFakeHost({ "GET /api/agents": { body: { sessions: [], next: null } } });
    handleServerEvent({ id: null, type: "ready", data: JSON.stringify({ serverTime: "2026-12-01T00:00:02Z", resumed: false }) });
    await expect.poll(() => requestedPaths(fresh)).toContain("/api/agents");
  });
});
