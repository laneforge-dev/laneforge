import type { AgentCatalogEntry } from "../../api/types/agentCatalog";

export function hooksProblem(agent: AgentCatalogEntry): string | null {
  const name = agent.displayName;
  switch (agent.hooks.status) {
    case "NotInstalled":
      return `${name}: plugin not installed.`;
    case "Outdated":
      return `${name}: plugin needs to be reinstalled.`;
    case "Untrusted":
      return `${name}: plugin hooks not trusted.`;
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
      return "Trust hooks";
    case "Outdated":
      return "Reinstall plugin";
    default:
      return "Install plugin";
  }
}
