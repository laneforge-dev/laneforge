import { ServerEventTypes, type ServerSentEvent } from "../../api/types/serverEvents";
import { runIsolated } from "../../lib/runIsolated";
import { flushAgentEvents } from "../../state/eventBatcher";
import type { ServerEventHandler } from "./serverEventHandler";

export function createServerEventDispatcher(handlers: readonly ServerEventHandler[]): (event: ServerSentEvent) => void {
  const handlersByType = new Map<string, ServerEventHandler>();
  for (const handler of handlers) {
    if (handlersByType.has(handler.type)) {
      throw new Error(`Duplicate server event handler for ${handler.type}`);
    }

    handlersByType.set(handler.type, handler);
  }

  return (event) => {
    if (event.type !== ServerEventTypes.agentEvent) {
      runIsolated("Agent event flush", flushAgentEvents);
    }

    const handler = handlersByType.get(event.type);
    if (handler) {
      runIsolated(`Server event handler ${event.type}`, () => handler.handle(event));
    }
  };
}
