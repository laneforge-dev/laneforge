import { useState } from "react";
import { toast } from "sonner";
import type { AgentCatalogEntry } from "../../api/types/agentCatalog";
import { ConfirmDialog } from "../../components/ConfirmDialog";
import { Button } from "@/components/ui/button";
import { removeAgentHooks, useAgentCatalog } from "./agentCatalogStore";

interface RemoveHooksButtonProps {
  agent: AgentCatalogEntry;
}

function consequences(agent: AgentCatalogEntry): string[] {
  const name = agent.displayName;
  return [
    `New ${name} sessions you start in a terminal no longer connect to Laneforge.`,
    "You can still watch them here, but you can't send them messages or continue them from Laneforge.",
    "Agents that Laneforge starts itself keep working."
  ];
}

async function remove(agent: AgentCatalogEntry) {
  try {
    await removeAgentHooks(agent.agentId);
    toast.success(`Removed the Laneforge plugin for ${agent.displayName}.`);
  } catch (error) {
    toast.error(error instanceof Error ? error.message : `The plugin for ${agent.displayName} could not be removed.`);
  }
}

export function RemoveHooksButton({ agent }: RemoveHooksButtonProps) {
  const { removing } = useAgentCatalog();
  const [confirming, setConfirming] = useState(false);
  if (agent.hooks.status !== "Installed" && agent.hooks.status !== "Untrusted" && agent.hooks.status !== "Outdated") {
    return null;
  }

  const busy = removing.includes(agent.agentId);
  return (
    <>
      <Button variant="ghost" disabled={busy} onClick={() => setConfirming(true)}>
        {busy ? "Removing…" : "Remove"}
      </Button>
      <ConfirmDialog
        open={confirming}
        title={`Remove the Laneforge plugin for ${agent.displayName}?`}
        body="This is what stops working. You can install the plugin again here anytime."
        detail={
          <ul className="list-disc space-y-1 pl-5 text-muted-foreground">
            {consequences(agent).map((line) => (
              <li key={line}>{line}</li>
            ))}
          </ul>
        }
        confirmLabel="Remove plugin"
        tone="danger"
        onConfirm={() => {
          setConfirming(false);
          void remove(agent);
        }}
        onCancel={() => setConfirming(false)}
      />
    </>
  );
}
