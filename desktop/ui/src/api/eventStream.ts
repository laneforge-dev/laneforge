import type { ApiClient } from "./apiClient";
import { SseParser } from "./sseParser";
import type { ServerSentEvent } from "./types/serverEvents";

const MAX_BACKOFF_MS = 10_000;

export interface EventStreamHandlers {
  onEvent: (event: ServerSentEvent) => void;
  onConnectionChange: (connected: boolean) => void;
}

export function connectEventStream(client: ApiClient, handlers: EventStreamHandlers): () => void {
  const controller = new AbortController();
  let attempt = 0;

  const run = async () => {
    while (!controller.signal.aborted) {
      try {
        const response = await fetch(`${client.baseUrl}/api/events`, {
          headers: { Authorization: client.authorization, Accept: "text/event-stream" },
          signal: controller.signal
        });
        if (!response.ok || !response.body) {
          throw new Error(`Event stream failed with ${response.status}`);
        }

        attempt = 0;
        handlers.onConnectionChange(true);
        const reader = response.body.pipeThrough(new TextDecoderStream()).getReader();
        const parser = new SseParser();
        for (;;) {
          const { value, done } = await reader.read();
          if (done) {
            break;
          }

          parser.feed(value).forEach(handlers.onEvent);
        }
      } catch {
        if (controller.signal.aborted) {
          return;
        }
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
    signal.addEventListener("abort", () => {
      clearTimeout(timer);
      resolve();
    });
  });
}
