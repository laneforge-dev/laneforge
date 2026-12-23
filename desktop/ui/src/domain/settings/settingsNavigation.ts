import { navigate } from "../../router/useRoute";
import { createStore } from "../../state/createStore";
import type { Route, SettingsPage } from "../../router/route";

export type SettingsTab = "workspace" | "agent-defaults" | "tools" | "agents" | "appearance";

export const requestedSettingsTabStore = createStore<SettingsTab | null>(null);

export const agentSettingsShownStore = createStore<boolean>(false);

export function openSettings(tab: SettingsTab): void {
  requestedSettingsTabStore.set(tab);
  navigate(settingsRoute(tab === "workspace" ? "general" : tab));
}

export function settingsRoute(page: SettingsPage): Route {
  return page === "general" ? { name: "settings" } : { name: "settings", page };
}
