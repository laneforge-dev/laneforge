import type { ApiClient } from "./apiClient";
import { SseParser } from "./sseParser";
import type { ServerSentEvent } from "./types/serverEvents";

const MAX_BACKOFF_MS = 10_000;
const SILENCE_LIMIT_MS = 35_000;

export interface EventStreamHandlers {
  onEvent: (event: ServerSentEvent) => void;
  onConnectionChange: (connected: boolean) => void;
}

type EventStreamClient = Pick<ApiClient, "baseUrl" | "authorization">;

export function connectEventStream(
  client: EventStreamClient,
  handlers: EventStreamHandlers,
  fetcher: typeof fetch = (...args) => fetch(...args),
  silenceLimitMs = SILENCE_LIMIT_MS
): () => void {
  const controller = new AbortController();
  let attempt = 0;
  let lastEventId: string | null = null;

  const run = async () => {
    while (!controller.signal.aborted) {
      const connection = new AbortController();
      const stopConnection = () => connection.abort();
      controller.signal.addEventListener("abort", stopConnection, { once: true });
      let watchdog = setTimeout(stopConnection, silenceLimitMs);
      const keepAlive = () => {
        clearTimeout(watchdog);
        watchdog = setTimeout(stopConnection, silenceLimitMs);
      };

      try {
        const headers: Record<string, string> = { Authorization: client.authorization, Accept: "text/event-stream" };
        if (lastEventId !== null) {
          headers["Last-Event-ID"] = lastEventId;
        }

        const response = await fetcher(`${client.baseUrl}/api/events`, { headers, signal: connection.signal });
        if (!response.ok || !response.body) {
          throw new Error(`Event stream failed with ${response.status}`);
        }

        attempt = 0;
        keepAlive();
        handlers.onConnectionChange(true);
        const reader = response.body.pipeThrough(new TextDecoderStream()).getReader();
        connection.signal.addEventListener("abort", () => void reader.cancel().catch(() => undefined), { once: true });
        const parser = new SseParser();
        for (;;) {
          const { value, done } = await reader.read();
          if (done) {
            break;
          }

          keepAlive();
          for (const event of parser.feed(value)) {
            if (event.id !== null) {
              lastEventId = event.id;
            }

            handlers.onEvent(event);
          }
        }
      } catch {
        if (controller.signal.aborted) {
          return;
        }
      } finally {
        clearTimeout(watchdog);
        controller.signal.removeEventListener("abort", stopConnection);
      }

      handlers.onConnectionChange(false);
      attempt += 1;
      await delay(Math.min(MAX_BACKOFF_MS, 500 * 2 ** attempt), controller.signal);
    }
  };

  void run();
  return () => controller.abort();
}

function delay(ms: number, signal: AbortSignal): Promise<void> {
  return new Promise((resolve) => {
    const timer = setTimeout(resolve, ms);
    signal.addEventListener(
      "abort",
      () => {
        clearTimeout(timer);
        resolve();
      },
      { once: true }
    );
  });
}
