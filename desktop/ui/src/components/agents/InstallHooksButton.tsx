import { toast } from "sonner";
import { ApiError } from "../../api/apiError";
import type { AgentCatalogEntry } from "../../api/types/agentCatalog";
import { Button } from "@/components/ui/button";
import { installAgentHooks, useAgentCatalog } from "../../domain/agentCatalog/agentCatalogStore";
import { formatProblem, t } from "@/i18n";
import { canInstallHooks, installHooksLabel } from "../../domain/agentCatalog/hooksProblem";

interface InstallHooksButtonProps {
  agent: AgentCatalogEntry;
}

async function install(agent: AgentCatalogEntry) {
  try {
    await installAgentHooks(agent.agentId);
  } catch (error) {
    toast.error(error instanceof ApiError ? formatProblem(error) : t("hooks.install.failed", { agent: agent.displayName }));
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
      {busy ? t("hooks.install.busy") : installHooksLabel(agent)}
    </Button>
  );
}
