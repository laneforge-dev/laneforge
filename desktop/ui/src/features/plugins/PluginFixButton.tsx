import { toast } from "sonner";
import type { PluginState } from "../../api/types/plugins";
import { Button } from "@/components/ui/button";
import { vendorLabel } from "../../lib/format";
import { installPlugin, usePlugins } from "./pluginsStore";

interface PluginFixButtonProps {
  plugin: PluginState;
}

async function fix(plugin: PluginState) {
  const name = vendorLabel(plugin.vendor);
  try {
    await installPlugin(plugin.vendor);
    toast.success(`Laneforge plugin for ${name} is ready. New terminal sessions connect.`);
  } catch (error) {
    toast.error(error instanceof Error ? error.message : `The plugin for ${name} could not be installed.`);
  }
}

export function PluginFixButton({ plugin }: PluginFixButtonProps) {
  const { installing } = usePlugins();
  if (plugin.status !== "NotInstalled" && plugin.status !== "HooksUntrusted") {
    return null;
  }

  const busy = installing.includes(plugin.vendor);
  const label = plugin.status === "NotInstalled" ? "Install plugin" : "Trust hooks";
  return (
    <Button variant="outline" disabled={busy} onClick={() => void fix(plugin)}>
      {busy ? "Installing…" : label}
    </Button>
  );
}
