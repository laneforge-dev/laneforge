import { navigate } from "../../router/useRoute";
import { createStore } from "../../state/createStore";

export type SettingsTab = "workspace" | "agent-defaults" | "tools" | "plugins" | "budgets" | "appearance";

export const requestedSettingsTabStore = createStore<SettingsTab | null>(null);

export function openSettings(tab: SettingsTab): void {
  requestedSettingsTabStore.set(tab);
  navigate({ name: "settings" });
}
