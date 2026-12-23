import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { ServerEventTypes } from "../api/types/serverEvents";
import { event } from "../test/fixtures";
import { eventBatchMs, flushAgentEvents } from "./eventBatcher";
import { handleServerEvent } from "../app/serverEvents/handleServerEvent";
import { agentEventsStore } from "./stores";

function live(sequence: number) {
  handleServerEvent({
    id: null,
    type: ServerEventTypes.agentEvent,
    data: JSON.stringify({ sessionId: "agent-1", laneId: "lane-1", event: event(sequence, { text: `e${sequence}` }) })
  });
}

function sequences(): number[] {
  return (agentEventsStore.get()["agent-1"] ?? []).map((item) => item.sequence);
}

describe("event batching", () => {
  beforeEach(() => {
    vi.useFakeTimers();
    agentEventsStore.set({ "agent-1": [event(1), event(2)] });
  });

  afterEach(() => {
    flushAgentEvents();
    vi.useRealTimers();
  });

  it("coalesces_a_burst_into_one_store_update_after_the_batch_window", () => {
    const updates = vi.fn();
    const unsubscribe = agentEventsStore.subscribe(updates);

    live(3);
    live(4);
    live(5);
    expect(sequences()).toEqual([1, 2]);

    vi.advanceTimersByTime(eventBatchMs);

    expect(sequences()).toEqual([1, 2, 3, 4, 5]);
    expect(updates).toHaveBeenCalledTimes(1);
    unsubscribe();
  });

  it("applies_queued_events_before_any_other_server_event", () => {
    live(3);

    handleServerEvent({ id: null, type: ServerEventTypes.settingsChanged, data: "{}" });

    expect(sequences()).toEqual([1, 2, 3]);
  });

  it("ignores_events_of_a_session_that_is_not_cached", () => {
    agentEventsStore.set({});

    live(3);
    flushAgentEvents();

    expect(agentEventsStore.get()).toEqual({});
  });
});
