import { useState } from "react";
import { Badge } from "@/components/ui/badge";
import type { AgentCatalogEntry } from "../../api/types/agentCatalog";
import { checkAgent, useAgentCatalog, type AgentCatalogState } from "../agentCatalog/agentCatalogStore";
import { useStore } from "../../state/createStore";
import { settingsStore } from "../../state/stores";
import { EditorSettingsRow } from "./EditorSettingsRow";
import { SettingsRow } from "./SettingsRow";
import { ExecutablePathRow, type DetectedPath } from "./ExecutablePathRow";
import { SettingsSection } from "./SettingsSection";
import { persistAgentPath } from "./persistSettings";

function detectedPath(state: AgentCatalogState, agent: AgentCatalogEntry): DetectedPath {
  if (state.checking.includes(agent.agentId)) {
    return { state: "checking" };
  }

  const path = agent.readiness.executablePath;
  return path ? { state: "found", path } : { state: "missing" };
}

function versions(agents: AgentCatalogEntry[]): string {
  return agents.map((agent) => `${agent.displayName} ${agent.readiness.version ?? "unknown"}`).join(" · ");
}

export function ExecutableSettings() {
  const settings = useStore(settingsStore);
  const catalog = useAgentCatalog();
  const agents = catalog.catalog?.agents ?? [];
  const tools = catalog.catalog?.tools ?? null;
  const [errors, setErrors] = useState<Record<string, string | undefined>>({});

  const save = async (agentId: string, path: string | null) => {
    const result = await persistAgentPath(agentId, path);
    setErrors((current) => ({ ...current, [agentId]: result["agents[0].executablePath"] ?? result["agents[0].agentId"] }));
    void checkAgent(agentId).catch(() => undefined);
  };

  return (
    <SettingsSection
      id="settings-executables"
      title="Tools"
      description="Executables available to local agents and the editor lanes open in. Leave a path empty to find the tool automatically."
    >
      {agents.map((agent) => (
        <ExecutablePathRow
          key={agent.agentId}
          id={`settings-${agent.agentId}`}
          label={`${agent.displayName} executable`}
          executable={agent.displayName}
          value={settings?.agents.find((path) => path.agentId === agent.agentId)?.executablePath ?? null}
          detected={detectedPath(catalog, agent)}
          error={errors[agent.agentId]}
          onCommit={(path) => void save(agent.agentId, path)}
        />
      ))}
      {agents.length > 0 && (
        <SettingsRow label="Installed versions" description={<span className="font-mono">{versions(agents)}</span>} />
      )}
      {tools && (
        <SettingsRow
          label="Git"
          description={
            <span className="font-mono">
              {tools.git.executablePath
                ? `${tools.git.executablePath}${tools.git.version ? ` · ${tools.git.version}` : ""}`
                : tools.git.message.text}
            </span>
          }
        >
          <Badge variant={tools.git.readiness === "Ready" ? "good" : "destructive"}>
            {tools.git.readiness === "Ready" ? "Ready" : tools.git.readiness === "TooOld" ? `Needs ${tools.git.minimumVersion}` : "Not found"}
          </Badge>
        </SettingsRow>
      )}
      {tools && (
        <SettingsRow
          label="GitHub CLI"
          description={
            <span className="font-mono">
              {tools.gitHub.found
                ? `gh${tools.gitHub.version ? ` · ${tools.gitHub.version}` : ""}${tools.gitHub.account ? ` · ${tools.gitHub.account}` : ""}`
                : "Not found. Install gh to create pull requests."}
            </span>
          }
        >
          {tools.gitHub.found && (
            <Badge variant={tools.gitHub.signedIn ? "good" : "default"}>{tools.gitHub.signedIn ? "Ready" : "Run gh auth login"}</Badge>
          )}
        </SettingsRow>
      )}
      <EditorSettingsRow />
    </SettingsSection>
  );
}
