import { toast } from "sonner";
import type { AgentCatalogEntry, AgentHookInstallStatus, AgentReadinessState } from "../../api/types/agentCatalog";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { checkAgent, useAgentCatalog } from "../agentCatalog/agentCatalogStore";
import { InstallHooksButton } from "../agentCatalog/InstallHooksButton";
import { RemoveHooksButton } from "../agentCatalog/RemoveHooksButton";
import { SettingsRow } from "./SettingsRow";
import { SettingsSection } from "./SettingsSection";

const readinessLabels: Record<AgentReadinessState, string> = {
  Ready: "Ready",
  Warning: "Ready with warnings",
  NotReady: "Not ready",
  CheckFailed: "Could not check"
};

const hookLabels: Record<AgentHookInstallStatus, string> = {
  Installed: "Plugin installed",
  NotInstalled: "Plugin not installed",
  Outdated: "Plugin outdated",
  Untrusted: "Hooks not trusted",
  CliMissing: "CLI not found",
  CheckFailed: "Plugin not checked"
};

function readinessVariant(state: AgentReadinessState) {
  switch (state) {
    case "Ready":
      return "good";
    case "NotReady":
      return "destructive";
    default:
      return "secondary";
  }
}

function hookVariant(status: AgentHookInstallStatus) {
  switch (status) {
    case "Installed":
      return "good";
    case "NotInstalled":
    case "Outdated":
    case "Untrusted":
      return "destructive";
    default:
      return "secondary";
  }
}

async function checkAgain(agent: AgentCatalogEntry) {
  try {
    await checkAgent(agent.agentId);
  } catch (error) {
    toast.error(error instanceof Error ? error.message : `${agent.displayName} could not be checked.`);
  }
}

function AgentDescription({ agent }: { agent: AgentCatalogEntry }) {
  const { readiness } = agent;
  const details = [readiness.version, readiness.executablePath].filter(Boolean).join(" · ");
  return (
    <span className="grid gap-1">
      <span>{readiness.message.text}</span>
      {details && <span className="font-mono">{details}</span>}
      {readiness.warnings.map((warning) => (
        <span key={warning.kind} className="text-warn">
          {warning.message.text}
        </span>
      ))}
      {agent.hooks.message && <span>{agent.hooks.message.text}</span>}
    </span>
  );
}

export function AgentCatalogSettings() {
  const state = useAgentCatalog();
  const agents = state.catalog?.agents ?? [];

  return (
    <SettingsSection
      id="settings-agents"
      title="Agents"
      description="Laneforge checks each agent before it starts one. The Laneforge plugin lets you message sessions you start in a terminal."
    >
      {agents.length === 0 ? (
        <SettingsRow label="Agent status" description={state.error ?? "Checking the installed agents."} />
      ) : (
        agents.map((agent) => (
          <SettingsRow key={agent.agentId} label={agent.displayName} description={<AgentDescription agent={agent} />}>
            <Badge variant={readinessVariant(agent.readiness.state)}>{readinessLabels[agent.readiness.state]}</Badge>
            <Badge variant={hookVariant(agent.hooks.status)}>{hookLabels[agent.hooks.status]}</Badge>
            <InstallHooksButton agent={agent} />
            <RemoveHooksButton agent={agent} />
            <Button variant="outline" disabled={state.checking.includes(agent.agentId)} onClick={() => void checkAgain(agent)}>
              {state.checking.includes(agent.agentId) ? "Checking…" : "Check again"}
            </Button>
          </SettingsRow>
        ))
      )}
    </SettingsSection>
  );
}
