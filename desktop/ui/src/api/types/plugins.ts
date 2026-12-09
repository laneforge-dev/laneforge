import type { AgentVendor } from "./agents";

export type PluginStatus = "Checking" | "Installed" | "NotInstalled" | "HooksUntrusted" | "CliMissing" | "CheckFailed";

export interface PluginState {
  vendor: AgentVendor;
  status: PluginStatus;
}

export interface GetPluginsResponse {
  plugins: PluginState[];
}
