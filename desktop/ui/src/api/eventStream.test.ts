import { afterEach, describe, expect, it, vi } from "vitest";
import { connectEventStream } from "./eventStream";
import type { ServerSentEvent } from "./types/serverEvents";

const client = { baseUrl: "http://127.0.0.1:4000", authorization: "Bearer test" };

function streamOf(text: string): Response {
  const body = new ReadableStream<Uint8Array>({
    start(controller) {
      controller.enqueue(new TextEncoder().encode(text));
      controller.close();
    }
  });
  return new Response(body, { status: 200, headers: { "Content-Type": "text/event-stream" } });
}

describe("connectEventStream", () => {
  afterEach(() => vi.useRealTimers());

  it("reconnect_should_send_the_last_event_id_it_received", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    const events: ServerSentEvent[] = [];
    const fetcher = vi
      .fn<typeof fetch>()
      .mockResolvedValueOnce(streamOf("id: 4\nevent: agent.event\ndata: {}\n\nevent: heartbeat\ndata: {}\n\n"))
      .mockResolvedValue(streamOf(""));

    const stop = connectEventStream(client, { onEvent: (event) => events.push(event), onConnectionChange: () => undefined }, fetcher);
    await vi.waitFor(() => expect(events).toHaveLength(2));
    await vi.advanceTimersByTimeAsync(1_000);
    stop();

    const headers = fetcher.mock.calls.map(([, init]) => (init?.headers ?? {}) as Record<string, string>);
    expect(headers[0]["Last-Event-ID"]).toBeUndefined();
    expect(headers[1]).toMatchObject({ Authorization: "Bearer test", "Last-Event-ID": "4" });
  });

  it("connection_changes_should_follow_the_stream", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    const changes: boolean[] = [];
    const fetcher = vi
      .fn<typeof fetch>()
      .mockResolvedValueOnce(streamOf("event: ready\ndata: {}\n\n"))
      .mockResolvedValue(new Response(null, { status: 503 }));

    const stop = connectEventStream(client, { onEvent: () => undefined, onConnectionChange: (connected) => changes.push(connected) }, fetcher);
    await vi.waitFor(() => expect(changes).toEqual([true, false]));
    stop();
  });

  it("a_silent_stream_should_count_as_disconnected", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    const changes: boolean[] = [];
    const silent = () => new Response(new ReadableStream<Uint8Array>(), { status: 200, headers: { "Content-Type": "text/event-stream" } });
    const fetcher = vi.fn<typeof fetch>().mockImplementation(() => Promise.resolve(silent()));

    const stop = connectEventStream(client, { onEvent: () => undefined, onConnectionChange: (connected) => changes.push(connected) }, fetcher, 5_000);
    await vi.waitFor(() => expect(changes).toEqual([true]));
    await vi.advanceTimersByTimeAsync(5_000);
    stop();

    expect(changes).toEqual([true, false]);
  });

  it("a_hanging_connect_should_be_given_up", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    const changes: boolean[] = [];
    const fetcher = vi.fn<typeof fetch>().mockImplementation(
      (_input, init) =>
        new Promise((_resolve, reject) => {
          init?.signal?.addEventListener("abort", () => reject(new DOMException("Aborted", "AbortError")));
        })
    );

    const stop = connectEventStream(client, { onEvent: () => undefined, onConnectionChange: (connected) => changes.push(connected) }, fetcher, 5_000);
    await vi.advanceTimersByTimeAsync(5_000);
    stop();

    expect(changes).toEqual([false]);
  });
});
