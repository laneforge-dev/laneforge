import { createStore } from "./createStore";

export const shortcutsDialogStore = createStore(false);

export function setShortcutsDialogOpen(open: boolean): void {
  shortcutsDialogStore.set(open);
}
