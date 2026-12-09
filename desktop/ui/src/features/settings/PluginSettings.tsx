import { toast } from "sonner";
import type { PluginState, PluginStatus } from "../../api/types/plugins";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { vendorLabel } from "../../lib/format";
import { PluginFixButton } from "../plugins/PluginFixButton";
import { PluginRemoveButton } from "../plugins/PluginRemoveButton";
import { recheckPlugins, usePlugins } from "../plugins/pluginsStore";
import { SettingsRow } from "./SettingsRow";
import { SettingsSection } from "./SettingsSection";

const statusLabels: Record<PluginStatus, string> = {
  Checking: "Checking…",
  Installed: "Installed",
  NotInstalled: "Not installed",
  HooksUntrusted: "Hooks not trusted",
  CliMissing: "CLI not found",
  CheckFailed: "Could not check"
};

function description(plugin: PluginState): string {
  const name = vendorLabel(plugin.vendor);
  switch (plugin.status) {
    case "Installed":
      return `Sessions you start in a terminal with ${name} connect to Laneforge.`;
    case "NotInstalled":
      return "Terminal sessions stay view only until you install it.";
    case "HooksUntrusted":
      return "Codex blocks the plugin hooks until you trust them.";
    case "CliMissing":
      return `${name} was not found. Set its path under Tools.`;
    case "CheckFailed":
      return `${name} did not report its plugins.`;
    case "Checking":
      return "Asking the CLI for installed plugins.";
  }
}

function badgeVariant(status: PluginStatus) {
  switch (status) {
    case "Installed":
      return "good";
    case "NotInstalled":
    case "HooksUntrusted":
      return "destructive";
    default:
      return "secondary";
  }
}

async function recheck() {
  try {
    await recheckPlugins();
  } catch (error) {
    toast.error(error instanceof Error ? error.message : "Plugin status could not be checked.");
  }
}

export function PluginSettings() {
  const state = usePlugins();

  return (
    <SettingsSection
      id="settings-plugins"
      title="Plugins"
      description="The Laneforge plugin lets you message Claude Code and Codex sessions you start in a terminal."
      action={
        <Button variant="outline" disabled={state.rechecking} onClick={() => void recheck()}>
          {state.rechecking ? "Checking…" : "Recheck"}
        </Button>
      }
    >
      {state.plugins.length === 0 ? (
        <SettingsRow label="Plugin status" description={state.error ?? "Asking the CLI for installed plugins."} />
      ) : (
        state.plugins.map((plugin) => (
          <SettingsRow key={plugin.vendor} label={vendorLabel(plugin.vendor)} description={description(plugin)}>
            <Badge variant={badgeVariant(plugin.status)}>{statusLabels[plugin.status]}</Badge>
            <PluginFixButton plugin={plugin} />
            <PluginRemoveButton plugin={plugin} />
          </SettingsRow>
        ))
      )}
    </SettingsSection>
  );
}
