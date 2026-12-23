import type { AgentMedia } from "../../../api/types/media";

type Listener = (media: AgentMedia) => void;

const listeners = new Set<Listener>();

export function publishMediaUpdate(media: AgentMedia): void {
  listeners.forEach((listener) => listener(media));
}

export function subscribeMediaUpdates(listener: Listener): () => void {
  listeners.add(listener);
  return () => listeners.delete(listener);
}
