import type { AgentCatalogEntry } from "../../api/types/agentCatalog";
import { t } from "@/i18n";

export function hooksProblem(agent: AgentCatalogEntry): string | null {
  const values = { agent: agent.displayName };
  switch (agent.hooks.status) {
    case "NotInstalled":
      return t("hooks.problem.NotInstalled", values);
    case "Outdated":
      return t("hooks.problem.Outdated", values);
    case "Untrusted":
      return t("hooks.problem.Untrusted", values);
    default:
      return null;
  }
}

export function canInstallHooks(agent: AgentCatalogEntry): boolean {
  return hooksProblem(agent) !== null;
}

export function installHooksLabel(agent: AgentCatalogEntry): string {
  switch (agent.hooks.status) {
    case "Untrusted":
      return t("hooks.install.label.Trust");
    case "Outdated":
      return t("hooks.install.label.Reinstall");
    default:
      return t("hooks.install.label.Install");
  }
}
