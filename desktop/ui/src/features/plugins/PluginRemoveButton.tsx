import { useState } from "react";
import { toast } from "sonner";
import type { PluginState } from "../../api/types/plugins";
import { ConfirmDialog } from "../../components/ConfirmDialog";
import { Button } from "@/components/ui/button";
import { vendorLabel } from "../../lib/format";
import { removePlugin, usePlugins } from "./pluginsStore";

interface PluginRemoveButtonProps {
  plugin: PluginState;
}

function consequences(plugin: PluginState): string[] {
  const name = vendorLabel(plugin.vendor);
  return [
    `New ${name} sessions you start in a terminal no longer connect to Laneforge.`,
    "You can still watch them here, but you can't send them messages or continue them from Laneforge.",
    ...(plugin.vendor === "Codex" ? ["Codex stops trusting the Laneforge hooks."] : []),
    "Agents that Laneforge starts itself keep working."
  ];
}

async function remove(plugin: PluginState) {
  const name = vendorLabel(plugin.vendor);
  try {
    await removePlugin(plugin.vendor);
    toast.success(`Removed the Laneforge plugin for ${name}.`);
  } catch (error) {
    toast.error(error instanceof Error ? error.message : `The plugin for ${name} could not be removed.`);
  }
}

export function PluginRemoveButton({ plugin }: PluginRemoveButtonProps) {
  const { removing } = usePlugins();
  const [confirming, setConfirming] = useState(false);
  if (plugin.status !== "Installed" && plugin.status !== "HooksUntrusted") {
    return null;
  }

  const name = vendorLabel(plugin.vendor);
  const busy = removing.includes(plugin.vendor);
  return (
    <>
      <Button variant="ghost" disabled={busy} onClick={() => setConfirming(true)}>
        {busy ? "Removing…" : "Remove"}
      </Button>
      <ConfirmDialog
        open={confirming}
        title={`Remove the Laneforge plugin for ${name}?`}
        body="This is what stops working. You can install the plugin again here anytime."
        detail={
          <ul className="list-disc space-y-1 pl-5 text-muted-foreground">
            {consequences(plugin).map((line) => (
              <li key={line}>{line}</li>
            ))}
          </ul>
        }
        confirmLabel="Remove plugin"
        tone="danger"
        onConfirm={() => {
          setConfirming(false);
          void remove(plugin);
        }}
        onCancel={() => setConfirming(false)}
      />
    </>
  );
}
