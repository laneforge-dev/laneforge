import { useState } from "react";
import { Badge } from "@/components/ui/badge";
import { useStore } from "../../state/createStore";
import { settingsStore } from "../../state/stores";
import { CodexAccountRow } from "./CodexAccountRow";
import { EditorSettingsRow } from "./EditorSettingsRow";
import { SettingsRow } from "./SettingsRow";
import { ExecutablePathRow, type DetectedPath } from "./ExecutablePathRow";
import { SettingsSection } from "./SettingsSection";
import { persistSettings, type SettingsErrors } from "./persistSettings";
import { useAgentTools, type AgentToolsState } from "./useAgentTools";

function detectedPath({ checking, tools }: AgentToolsState, tool: "claudePath" | "codexPath"): DetectedPath {
  if (!tools) {
    return checking ? { state: "checking" } : { state: "unavailable" };
  }

  const path = tools[tool];
  return path ? { state: "found", path } : { state: "missing" };
}

export function ExecutableSettings() {
  const settings = useStore(settingsStore);
  const [errors, setErrors] = useState<SettingsErrors>({});
  const agentTools = useAgentTools();

  const save = async (field: "claudePath" | "codexPath", path: string | null) => {
    const result = await persistSettings({ [field]: path });
    setErrors((current) => ({ ...current, [field]: result[field] }));
    void agentTools.refresh();
  };

  return (
    <SettingsSection
      id="settings-executables"
      title="Tools"
      description="Executables available to local agents and the editor lanes open in. Leave a path empty to find the tool automatically."
    >
      <ExecutablePathRow
        id="settings-claude"
        label="Claude Code executable"
        executable="claude"
        value={settings?.claudePath ?? null}
        detected={detectedPath(agentTools, "claudePath")}
        error={errors.claudePath}
        onCommit={(path) => void save("claudePath", path)}
      />
      <ExecutablePathRow
        id="settings-codex"
        label="Codex executable"
        executable="codex"
        value={settings?.codexPath ?? null}
        detected={detectedPath(agentTools, "codexPath")}
        error={errors.codexPath}
        onCommit={(path) => void save("codexPath", path)}
      />
      {agentTools.tools && (
        <SettingsRow
          label="Installed versions"
          description={
            <span className="font-mono">
              Claude Code {agentTools.tools.claudeVersion ?? "unknown"} · Codex {agentTools.tools.codexVersion ?? "unknown"}
            </span>
          }
        />
      )}
      {agentTools.tools && (
        <SettingsRow
          label="GitHub CLI"
          description={
            <span className="font-mono">
              {agentTools.tools.gitHubCliPath
                ? `${agentTools.tools.gitHubCliPath}${agentTools.tools.gitHubCliVersion ? ` · ${agentTools.tools.gitHubCliVersion}` : ""}`
                : "Not found. Install gh to create pull requests."}
            </span>
          }
        >
          {agentTools.tools.gitHubCliPath && (
            <Badge variant={agentTools.tools.gitHubAuthenticated ? "good" : "default"}>
              {agentTools.tools.gitHubAuthenticated ? "Ready" : "Run gh auth login"}
            </Badge>
          )}
        </SettingsRow>
      )}
      {agentTools.tools?.codexLogin === "NotLoggedIn" && (
        <CodexAccountRow checking={agentTools.checking} onCheckAgain={() => void agentTools.refresh()} />
      )}
      <EditorSettingsRow />
    </SettingsSection>
  );
}
