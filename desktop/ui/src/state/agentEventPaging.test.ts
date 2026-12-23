import { describe, expect, it } from "vitest";
import { connectFakeHost } from "../test/fakeHost";
import { event } from "../test/fixtures";
import { ServerEventTypes } from "../api/types/serverEvents";
import { EVENT_PAGE, loadOlderAgentEvents, openAgentEvents } from "./actions";
import { handleServerEvent } from "../app/serverEvents/handleServerEvent";
import { agentEventsStore, agentHistoryStore } from "./stores";

function range(from: number, to: number) {
  return Array.from({ length: to - from + 1 }, (_, index) => event(from + index, { text: `e${from + index}` }));
}

function host(total: number) {
  const history = range(1, total);
  return connectFakeHost({
    "GET /api/agents/agent-1/events": (_init, url) => {
      const limit = Number(url.searchParams.get("limit"));
      const after = url.searchParams.get("after");
      if (after !== null) {
        return { body: history.filter((item) => item.sequence > Number(after)).slice(0, limit) };
      }
      const before = url.searchParams.get("before");
      const upper = before === null ? Infinity : Number(before);
      return { body: history.filter((item) => item.sequence < upper).slice(-limit) };
    }
  });
}

function requested(fetcher: ReturnType<typeof host>) {
  return fetcher.mock.calls.map(([url]) => new URL(String(url)).search);
}

function sequences() {
  return agentEventsStore.get()["agent-1"].map((item) => item.sequence);
}

describe("agent event paging", () => {
  it("opens_a_session_with_one_request_for_its_newest_page", async () => {
    const fetcher = host(2000);

    await Promise.all([openAgentEvents("agent-1"), openAgentEvents("agent-1")]);

    expect(requested(fetcher)).toEqual([`?limit=${EVENT_PAGE}`]);
    expect(sequences()).toEqual(range(2000 - EVENT_PAGE + 1, 2000).map((item) => item.sequence));
    expect(agentHistoryStore.get()["agent-1"]).toEqual({ hasOlder: true });
  });

  it("loads_older_pages_before_the_first_loaded_event_until_the_start", async () => {
    const fetcher = host(EVENT_PAGE + 50);
    await openAgentEvents("agent-1");

    await loadOlderAgentEvents("agent-1");

    expect(requested(fetcher).at(-1)).toBe(`?before=51&limit=${EVENT_PAGE}`);
    expect(sequences()).toEqual(range(1, EVENT_PAGE + 50).map((item) => item.sequence));
    expect(agentHistoryStore.get()["agent-1"]).toEqual({ hasOlder: false });

    await loadOlderAgentEvents("agent-1");
    expect(fetcher).toHaveBeenCalledTimes(2);
  });

  it("reopens_from_the_cache_and_only_fetches_newer_events", async () => {
    host(30);
    await openAgentEvents("agent-1");
    const fetcher = host(35);

    await openAgentEvents("agent-1");

    expect(requested(fetcher)).toEqual([`?after=30&limit=${EVENT_PAGE}`]);
    expect(sequences()).toEqual(range(1, 35).map((item) => item.sequence));
    expect(agentHistoryStore.get()["agent-1"]).toEqual({ hasOlder: false });
  });

  it("starts_again_from_the_newest_page_when_too_much_happened_while_away", async () => {
    host(30);
    await openAgentEvents("agent-1");
    const fetcher = host(30 + EVENT_PAGE + 10);

    await openAgentEvents("agent-1");

    expect(requested(fetcher)).toEqual([`?after=30&limit=${EVENT_PAGE}`, `?limit=${EVENT_PAGE}`]);
    expect(sequences()[0]).toBe(41);
    expect(agentHistoryStore.get()["agent-1"]).toEqual({ hasOlder: true });
  });

  it("keeps_live_events_that_arrive_while_the_first_page_loads", async () => {
    connectFakeHost({
      "GET /api/agents/agent-1/events": () => {
        handleServerEvent({ id: null, type: ServerEventTypes.agentEvent, data: JSON.stringify({ sessionId: "agent-1", laneId: "lane-1", event: event(4, { text: "live" }) }) });
        return { body: range(1, 3) };
      }
    });

    await openAgentEvents("agent-1");

    expect(sequences()).toEqual([1, 2, 3, 4]);
  });
});
