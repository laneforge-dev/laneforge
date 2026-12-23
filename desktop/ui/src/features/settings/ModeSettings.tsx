import { useState } from "react";
import { Switch } from "@/components/ui/switch";
import type { AgentMode } from "../../api/types/agents";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { t } from "@/i18n";
import { useStore } from "../../state/createStore";
import { settingsStore } from "../../state/stores";
import { agentModeLabel, agentModes } from "../../domain/lanes/modeLabels";
import { SettingsRow } from "@/components/settings/SettingsRow";
import { settingsSelectClass } from "@/components/settings/settingsControl";
import { RowCard } from "./ToolCard";
import { persistSettings } from "./persistSettings";

export function ModeSettings() {
  const settings = useStore(settingsStore);
  const [error, setError] = useState<string | null>(null);
  const mode = settings?.defaultMode ?? "acceptEdits";
  const loading = settings === null;

  const change = async (next: string) => {
    const result = await persistSettings({ defaultMode: next as AgentMode });
    setError(result.errors.defaultMode ?? null);
  };

  return (
    <RowCard>
      <SettingsRow
        label={t("settings.modes.permissionMode")}
        info={t("settings.modes.permissionModeInfo", {
          ask: agentModeLabel("default"),
          acceptEdits: agentModeLabel("acceptEdits"),
          plan: agentModeLabel("plan")
        })}
        htmlFor="settings-default-mode"
        error={error}
      >
        <Select disabled={loading} value={mode} onValueChange={(value) => void change(value)}>
          <SelectTrigger id="settings-default-mode" className={settingsSelectClass}>
            <SelectValue />
          </SelectTrigger>
          <SelectContent>
            {agentModes.map((candidate) => (
              <SelectItem key={candidate} value={candidate}>
                {agentModeLabel(candidate)}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      </SettingsRow>
    </RowCard>
  );
}

export function SessionSettings() {
  const settings = useStore(settingsStore);

  return (
    <RowCard>
      <SettingsRow
        label={t("settings.modes.discoverSessions")}
        info={t("settings.modes.discoverSessionsInfo")}
        htmlFor="settings-discover-sessions"
      >
        <Switch
          id="settings-discover-sessions"
          disabled={settings === null}
          checked={settings?.discoverSessions ?? false}
          onCheckedChange={(checked) => void persistSettings({ discoverSessions: checked })}
        />
      </SettingsRow>
    </RowCard>
  );
}
