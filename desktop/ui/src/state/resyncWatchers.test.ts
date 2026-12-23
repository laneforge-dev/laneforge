import { afterEach, describe, expect, it } from "vitest";
import { connectFakeHost } from "../test/fakeHost";
import { event } from "../test/fixtures";
import { watchAgentEvents } from "./agentEventWatchers";
import { handleServerEvent } from "../app/serverEvents/handleServerEvent";
import { agentEventsStore, agentHistoryStore } from "./stores";

function eventPaths(fetcher: ReturnType<typeof connectFakeHost>): string[] {
  return fetcher.mock.calls.map(([url]) => new URL(String(url)).pathname).filter((path) => path.endsWith("/events"));
}

describe("resync", () => {
  const releases: (() => void)[] = [];

  afterEach(() => {
    releases.splice(0).forEach((release) => release());
  });

  it("reloads_only_watched_sessions_and_evicts_the_others", async () => {
    agentEventsStore.set({ "agent-1": [event(1)], "agent-2": [event(1)] });
    agentHistoryStore.set({ "agent-1": { hasOlder: false }, "agent-2": { hasOlder: false } });
    releases.push(watchAgentEvents("agent-1"));
    const fetcher = connectFakeHost({
      "GET /api/agents": { body: { sessions: [], next: null } },
      "GET /api/agents/agent-1/events": { body: [] }
    });

    handleServerEvent({ id: "1", type: "resync", data: "{}" });

    await expect.poll(() => eventPaths(fetcher)).toEqual(["/api/agents/agent-1/events"]);
    expect(agentEventsStore.get()["agent-2"]).toBeUndefined();
    expect(agentHistoryStore.get()["agent-2"]).toBeUndefined();
    expect(agentEventsStore.get()["agent-1"]).toBeDefined();
  });

  it("counts_every_watcher_before_a_session_counts_as_unwatched", async () => {
    agentEventsStore.set({ "agent-1": [event(1)] });
    agentHistoryStore.set({ "agent-1": { hasOlder: false } });
    const first = watchAgentEvents("agent-1");
    const second = watchAgentEvents("agent-1");
    first();
    first();
    releases.push(second);
    const fetcher = connectFakeHost({
      "GET /api/agents": { body: { sessions: [], next: null } },
      "GET /api/agents/agent-1/events": { body: [] }
    });

    handleServerEvent({ id: "1", type: "resync", data: "{}" });

    await expect.poll(() => eventPaths(fetcher)).toEqual(["/api/agents/agent-1/events"]);
  });
});
