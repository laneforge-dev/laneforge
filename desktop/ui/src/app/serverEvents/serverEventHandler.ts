import type { ServerEventType, ServerSentEvent } from "../../api/types/serverEvents";

export interface ServerEventHandler {
  readonly type: ServerEventType;
  readonly handle: (event: ServerSentEvent) => void | Promise<void>;
}

export function parseEventData<T>(event: ServerSentEvent): T | null {
  try {
    return JSON.parse(event.data) as T;
  } catch {
    return null;
  }
}

export function payloadHandler<T>(type: ServerEventType, handle: (payload: T) => void | Promise<void>): ServerEventHandler {
  return {
    type,
    handle: (event) => {
      const payload = parseEventData<T>(event);
      return payload ? handle(payload) : undefined;
    }
  };
}
