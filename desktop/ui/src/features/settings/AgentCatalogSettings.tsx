import { Info } from "lucide-react";
import { toast } from "sonner";
import type { AgentCatalogEntry, AgentHookInstallStatus, AgentReadinessState } from "../../api/types/agentCatalog";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Hint } from "../../components/Hint";
import { cn } from "@/lib/utils";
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

function readinessNotes(agent: AgentCatalogEntry): string[] {
  const { readiness } = agent;
  const message = readiness.state === "Ready" ? [] : [readiness.message.text];
  return [...new Set([...message, ...readiness.warnings.map((warning) => warning.message.text)].filter(Boolean))];
}

function ReadinessNotes({ agent }: { agent: AgentCatalogEntry }) {
  const notes = readinessNotes(agent);
  if (notes.length === 0) {
    return null;
  }

  return (
    <Hint
      label={
        <span className="grid gap-1">
          {notes.map((note) => (
            <span key={note}>{note}</span>
          ))}
        </span>
      }
    >
      <button
        type="button"
        aria-label={`${agent.displayName} readiness details`}
        className="inline-flex size-6 items-center justify-center rounded-sm text-muted-foreground hover:text-text focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
      >
        <Info aria-hidden="true" strokeWidth={1.8} className="size-4" />
      </button>
    </Hint>
  );
}

function ButtonLabel({ hidden, children }: { hidden: boolean; children: string }) {
  return (
    <span aria-hidden={hidden || undefined} className={cn("col-start-1 row-start-1", hidden && "invisible")}>
      {children}
    </span>
  );
}

function AgentDescription({ agent }: { agent: AgentCatalogEntry }) {
  const { readiness } = agent;
  const details = [readiness.version, readiness.executablePath].filter(Boolean).join(" · ");
  if (!details && !agent.hooks.message) {
    return null;
  }

  return (
    <span className="grid gap-1">
      {details && <span className="font-mono">{details}</span>}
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
            <span className="inline-flex items-center gap-1">
              <Badge variant={readinessVariant(agent.readiness.state)}>{readinessLabels[agent.readiness.state]}</Badge>
              <ReadinessNotes agent={agent} />
            </span>
            <Badge variant={hookVariant(agent.hooks.status)}>{hookLabels[agent.hooks.status]}</Badge>
            <InstallHooksButton agent={agent} />
            <RemoveHooksButton agent={agent} />
            <Button variant="outline" disabled={state.checking.includes(agent.agentId)} onClick={() => void checkAgain(agent)}>
              <span className="grid">
                <ButtonLabel hidden={state.checking.includes(agent.agentId)}>Check again</ButtonLabel>
                <ButtonLabel hidden={!state.checking.includes(agent.agentId)}>Checking…</ButtonLabel>
              </span>
            </Button>
          </SettingsRow>
        ))
      )}
    </SettingsSection>
  );
}
