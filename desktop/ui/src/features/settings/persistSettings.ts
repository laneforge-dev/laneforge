import { toast } from "sonner";
import { ApiError } from "../../api/apiError";
import type { UpdateSettingsRequest } from "../../api/types/settings";
import { saveSettings } from "../../state/actions";
import { settingsStore } from "../../state/stores";

export type SettingsErrors = Record<string, string | undefined>;

const fields = ["defaultMode", "preferredAgent", "editor", "agents[0].agentId", "agents[0].executablePath"];

export async function persistSettings(change: Partial<UpdateSettingsRequest>): Promise<SettingsErrors> {
  const current = settingsStore.get();
  if (!current) {
    return {};
  }

  try {
    await saveSettings({ defaultMode: current.defaultMode, ...change });
    toast.success("Settings saved");
    return {};
  } catch (error) {
    if (error instanceof ApiError) {
      const errors: SettingsErrors = {};
      for (const field of fields) {
        const message = error.fieldError(field);
        if (message) {
          errors[field] = message;
        }
      }

      if (Object.keys(errors).length === 0) {
        toast.error(error.message);
      }

      return errors;
    }

    toast.error("Settings could not be saved.");
    return {};
  }
}

export function persistAgentPath(agentId: string, executablePath: string | null): Promise<SettingsErrors> {
  return persistSettings({ agents: [{ agentId, executablePath }] });
}
