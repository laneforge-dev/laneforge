import { isOnLaneList, pointerIsOverLaneList } from "../../lib/laneListPointer";
import { createStore } from "../../state/createStore";

export const heldReadSessionsStore = createStore<ReadonlySet<string>>(new Set());

let stopWaiting: (() => void) | null = null;
const leaving = new Set<string>();

function release(): void {
  stopWaiting?.();
  stopWaiting = null;
  const next = new Set([...heldReadSessionsStore.get()].filter((id) => !leaving.has(id)));
  leaving.clear();
  heldReadSessionsStore.set(next);
}

function releaseOffList(event: PointerEvent): void {
  if (!isOnLaneList(event.target)) {
    release();
  }
}

export function holdReadSession(id: string): void {
  leaving.delete(id);
  if (!heldReadSessionsStore.get().has(id)) {
    heldReadSessionsStore.set((current) => new Set([...current, id]));
  }
}

export function releaseReadSession(id: string): void {
  if (!heldReadSessionsStore.get().has(id)) {
    return;
  }

  leaving.add(id);
  if (!pointerIsOverLaneList()) {
    release();
    return;
  }

  if (!stopWaiting) {
    document.addEventListener("pointermove", releaseOffList);
    stopWaiting = () => document.removeEventListener("pointermove", releaseOffList);
  }
}
