import type { PluginState } from "../../api/types/plugins";
import { vendorLabel } from "../../lib/format";

export function pluginProblem(plugin: PluginState): string | null {
  const name = vendorLabel(plugin.vendor);
  switch (plugin.status) {
    case "NotInstalled":
      return `${name}: plugin not installed.`;
    case "HooksUntrusted":
      return `${name}: plugin hooks not trusted.`;
    default:
      return null;
  }
}
