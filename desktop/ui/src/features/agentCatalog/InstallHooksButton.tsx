import { toast } from "sonner";
import type { AgentCatalogEntry } from "../../api/types/agentCatalog";
import { Button } from "@/components/ui/button";
import { installAgentHooks, useAgentCatalog } from "./agentCatalogStore";
import { canInstallHooks, installHooksLabel } from "./hooksProblem";

interface InstallHooksButtonProps {
  agent: AgentCatalogEntry;
}

async function install(agent: AgentCatalogEntry) {
  try {
    await installAgentHooks(agent.agentId);
    toast.success(`Laneforge plugin for ${agent.displayName} is ready. New terminal sessions connect.`);
  } catch (error) {
    toast.error(error instanceof Error ? error.message : `The plugin for ${agent.displayName} could not be installed.`);
  }
}

export function InstallHooksButton({ agent }: InstallHooksButtonProps) {
  const { installing } = useAgentCatalog();
  if (!canInstallHooks(agent)) {
    return null;
  }

  const busy = installing.includes(agent.agentId);
  return (
    <Button variant="outline" disabled={busy} onClick={() => void install(agent)}>
      {busy ? "Installing…" : installHooksLabel(agent)}
    </Button>
  );
}
