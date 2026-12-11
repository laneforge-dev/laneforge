import { useState } from "react";
import type { AgentMode, AgentVendor } from "../../api/types/agents";
import { Select } from "../../components/Select";
import { useStore } from "../../state/createStore";
import { settingsStore } from "../../state/stores";
import { agentModes, modeLabels } from "../agents/modeLabels";
import { SettingsRow } from "./SettingsRow";
import { SettingsSection } from "./SettingsSection";
import { persistSettings } from "./persistSettings";

const modeDescriptions: Record<AgentMode, string> = {
  acceptEdits: "Edits files inside its own worktree without asking.",
  plan: "Reads the code and proposes a plan, never changes files.",
  default: "Stops and asks before edits and commands."
};

export function ModeSettings() {
  const settings = useStore(settingsStore);
  const [error, setError] = useState<string | null>(null);
  const mode = settings?.defaultMode ?? "acceptEdits";

  const change = async (next: string) => {
    const result = await persistSettings({ defaultMode: next as AgentMode });
    setError(result.defaultMode ?? null);
  };

  const controlClass = "w-[220px] max-[780px]:w-full";

  return (
    <SettingsSection id="settings-modes" title="Agent defaults" description="Starting values for new sessions. Each agent can override them.">
      <SettingsRow label="Preferred agent" description="Used when a task does not name an agent." htmlFor="settings-preferred-agent">
        <Select
          id="settings-preferred-agent"
          className={controlClass}
          value={settings?.preferredVendor ?? "ClaudeCode"}
          onChange={(event) => void persistSettings({ preferredVendor: event.target.value as AgentVendor })}
        >
          <option value="ClaudeCode">Claude Code</option>
          <option value="Codex">Codex</option>
        </Select>
      </SettingsRow>
      <SettingsRow label="Permission mode" description={modeDescriptions[mode]} htmlFor="settings-default-mode" error={error}>
        <Select id="settings-default-mode" className="w-[220px] max-[780px]:w-full" value={mode} onChange={(event) => void change(event.target.value)}>
          {agentModes.map((candidate) => (
            <option key={candidate} value={candidate}>
              {modeLabels[candidate]}
            </option>
          ))}
        </Select>
      </SettingsRow>
      <SettingsRow label="Worktree isolation" description="Every agent gets its own branch and worktree.">
        <span className="text-muted-foreground">Always</span>
      </SettingsRow>
      <SettingsRow label="Response style" description="Default detail level for routine progress and handoffs." htmlFor="settings-response-style">
        <Select
          id="settings-response-style"
          className={controlClass}
          value={settings?.conciseResponses ? "concise" : "detailed"}
          onChange={(event) => void persistSettings({ conciseResponses: event.target.value === "concise" })}
        >
          <option value="concise">Concise</option>
          <option value="detailed">Detailed</option>
        </Select>
      </SettingsRow>
      <SettingsRow label="Command output" description="Compact successful output while preserving failures." htmlFor="settings-command-output">
        <Select
          id="settings-command-output"
          className={controlClass}
          value={settings?.compactCommandOutput ? "compact" : "full"}
          onChange={(event) => void persistSettings({ compactCommandOutput: event.target.value === "compact" })}
        >
          <option value="compact">Compact</option>
          <option value="full">Full</option>
        </Select>
      </SettingsRow>
      <SettingsRow
        label="Discover sessions automatically"
        description="Adds Claude Code and Codex sessions you start in a terminal inside a registered repository. When off, use Import sessions… instead."
        htmlFor="settings-discover-sessions"
      >
        <input
          id="settings-discover-sessions"
          type="checkbox"
          role="switch"
          className="size-4 accent-[var(--accent)]"
          checked={settings?.discoverSessions ?? false}
          onChange={(event) => void persistSettings({ discoverSessions: event.target.checked })}
        />
      </SettingsRow>
    </SettingsSection>
  );
}
