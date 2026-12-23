import { toast } from "sonner";
import { ApiError } from "../../api/apiError";
import type { UpdateSettingsRequest } from "../../api/types/settings";
import { formatProblem, t } from "@/i18n";
import { saveSettings } from "../../state/actions";
import { settingsStore } from "../../state/stores";
import { fieldMessage } from "./errorMessages";
import type { ModelChoice } from "../../domain/agentModels/agentModels";

type SettingsErrors = Record<string, string | undefined>;

interface SettingsResult {
  saved: boolean;
  errors: SettingsErrors;
}

const fields = ["defaultMode", "editor", "agents[0].agentId", "agents[0].executablePath"];

export async function persistSettings(change: UpdateSettingsRequest): Promise<SettingsResult> {
  if (!settingsStore.get()) {
    toast.error(t("settings.notLoaded"));
    return { saved: false, errors: {} };
  }

  try {
    await saveSettings(change);
    return { saved: true, errors: {} };
  } catch (error) {
    if (error instanceof ApiError) {
      const errors: SettingsErrors = {};
      for (const field of fields) {
        const message = fieldMessage(error, field);
        if (message) {
          errors[field] = message;
        }
      }

      if (Object.keys(errors).length === 0) {
        toast.error(formatProblem(error));
      }

      return { saved: false, errors };
    }

    toast.error(t("settings.saveFailed"));
    return { saved: false, errors: {} };
  }
}

export function persistAgentPath(agentId: string, executablePath: string | null): Promise<SettingsResult> {
  return persistSettings({ agents: [{ agentId, executablePath }] });
}

export async function persistAgentModel(choice: ModelChoice): Promise<boolean> {
  try {
    await saveSettings({ agentModels: [{ agentId: choice.agentId, model: choice.model, effort: choice.effort }] });
    return true;
  } catch (error) {
    toast.error(error instanceof ApiError ? formatProblem(error) : t("settings.agents.defaultModelFailed"));
    return false;
  }
}
