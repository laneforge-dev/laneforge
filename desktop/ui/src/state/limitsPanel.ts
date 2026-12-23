import { createStore } from "./createStore";

export const limitsPanelStore = createStore(false);

export function setLimitsPanelOpen(open: boolean): void {
  limitsPanelStore.set(open);
}

export function openLimitsPanel(): void {
  setLimitsPanelOpen(true);
}

export function toggleLimitsPanel(): void {
  setLimitsPanelOpen(!limitsPanelStore.get());
}
