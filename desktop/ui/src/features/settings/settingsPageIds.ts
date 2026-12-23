import type { SettingsTab } from "../../domain/settings/settingsNavigation";
import type { SettingsPage } from "../../router/route";

export type SettingsPageId = SettingsPage;

export function pageForTab(tab: SettingsTab): SettingsPageId {
  return tab === "workspace" ? "general" : tab;
}
