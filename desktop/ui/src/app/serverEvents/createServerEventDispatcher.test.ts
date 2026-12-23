import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { connectEventStream } from "../../api/eventStream";
import { ServerEventTypes, type ServerEventType, type ServerSentEvent } from "../../api/types/serverEvents";
import { flushAgentEvents } from "../../state/eventBatcher";
import { agentEventsStore } from "../../state/stores";
import { event } from "../../test/fixtures";
import { createServerEventDispatcher } from "./createServerEventDispatcher";
import { agentEventHandler } from "./handlers/agents";
import { payloadHandler } from "./serverEventHandler";

function serverEvent(type: string, data = "{}"): ServerSentEvent {
  return { id: null, type, data };
}

function failingHandler(type: ServerEventType, failure: Error) {
  return {
    type,
    handle: () => {
      throw failure;
    }
  };
}

function agentEvent(sequence: number): ServerSentEvent {
  return serverEvent(ServerEventTypes.agentEvent, JSON.stringify({ sessionId: "agent-1", laneId: "lane-1", event: event(sequence) }));
}

function sequences(): number[] {
  return (agentEventsStore.get()["agent-1"] ?? []).map((item) => item.sequence);
}

describe("createServerEventDispatcher", () => {
  const logged = vi.spyOn(console, "error");

  beforeEach(() => {
    logged.mockReset().mockImplementation(() => undefined);
  });

  afterEach(() => {
    flushAgentEvents();
  });

  it("dispatches_the_parsed_payload_to_the_handler_of_the_type", () => {
    const updated = vi.fn();
    const removed = vi.fn();
    const dispatch = createServerEventDispatcher([
      payloadHandler(ServerEventTypes.taskUpdated, updated),
      payloadHandler(ServerEventTypes.taskRemoved, removed)
    ]);

    dispatch(serverEvent(ServerEventTypes.taskUpdated, JSON.stringify({ value: 7 })));

    expect(updated).toHaveBeenCalledExactlyOnceWith({ value: 7 });
    expect(removed).not.toHaveBeenCalled();
  });

  it("skips_malformed_payloads_and_unknown_types", () => {
    const handler = vi.fn();
    const dispatch = createServerEventDispatcher([payloadHandler(ServerEventTypes.taskUpdated, handler)]);

    dispatch(serverEvent(ServerEventTypes.taskUpdated, "{"));
    dispatch(serverEvent("test.unknown"));

    expect(handler).not.toHaveBeenCalled();
    expect(logged).not.toHaveBeenCalled();
  });

  it("throws_when_a_type_has_two_handlers", () => {
    const handler = payloadHandler(ServerEventTypes.taskUpdated, () => undefined);

    expect(() => createServerEventDispatcher([handler, { ...handler }])).toThrow("Duplicate server event handler for task.updated");
  });

  it("logs_a_throwing_handler_and_still_runs_the_others", () => {
    const failure = new Error("broken");
    const removed = vi.fn();
    const dispatch = createServerEventDispatcher([
      failingHandler(ServerEventTypes.taskUpdated, failure),
      payloadHandler(ServerEventTypes.taskRemoved, removed)
    ]);

    dispatch(serverEvent(ServerEventTypes.taskUpdated));
    dispatch(serverEvent(ServerEventTypes.taskRemoved));

    expect(logged).toHaveBeenCalledExactlyOnceWith("Server event handler task.updated failed", failure);
    expect(removed).toHaveBeenCalledTimes(1);
  });

  it("logs_a_handler_that_rejects", async () => {
    const failure = new Error("offline");
    const dispatch = createServerEventDispatcher([payloadHandler(ServerEventTypes.taskUpdated, () => Promise.reject(failure))]);

    dispatch(serverEvent(ServerEventTypes.taskUpdated));

    await vi.waitFor(() => expect(logged).toHaveBeenCalledExactlyOnceWith("Server event handler task.updated failed", failure));
  });

  it("does_not_reconnect_the_stream_when_a_handler_throws", async () => {
    const removed = vi.fn();
    const connectionChanges: boolean[] = [];
    const dispatch = createServerEventDispatcher([
      failingHandler(ServerEventTypes.taskUpdated, new Error("broken")),
      payloadHandler(ServerEventTypes.taskRemoved, removed)
    ]);
    const body = new ReadableStream<Uint8Array>({
      start: (controller) => controller.enqueue(new TextEncoder().encode("event: task.updated\ndata: {}\n\nevent: task.removed\ndata: {}\n\n"))
    });
    const fetcher = vi.fn<typeof fetch>().mockResolvedValue(new Response(body, { status: 200 }));

    const stop = connectEventStream(
      { baseUrl: "http://127.0.0.1:4000", authorization: "Bearer test" },
      { onEvent: dispatch, onConnectionChange: (connected) => connectionChanges.push(connected) },
      fetcher
    );
    await vi.waitFor(() => expect(removed).toHaveBeenCalledTimes(1));

    expect(connectionChanges).toEqual([true]);
    expect(fetcher).toHaveBeenCalledTimes(1);
    stop();
  });

  it("applies_queued_agent_events_before_the_handler_of_any_other_type_runs", () => {
    agentEventsStore.set({ "agent-1": [event(1)] });
    const seenByHandler: number[][] = [];
    const dispatch = createServerEventDispatcher([
      agentEventHandler,
      payloadHandler(ServerEventTypes.taskUpdated, () => {
        seenByHandler.push(sequences());
      })
    ]);

    dispatch(agentEvent(2));
    dispatch(agentEvent(3));
    expect(sequences()).toEqual([1]);

    dispatch(serverEvent(ServerEventTypes.taskUpdated));

    expect(seenByHandler).toEqual([[1, 2, 3]]);
  });
});
