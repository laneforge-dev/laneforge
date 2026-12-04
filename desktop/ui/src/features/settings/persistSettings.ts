import { toast } from "sonner";
import { ApiError } from "../../api/apiError";
import type { Settings } from "../../api/types/settings";
import { saveSettings } from "../../state/actions";
import { settingsStore } from "../../state/stores";

export type SettingsErrors = Partial<Record<keyof Settings, string>>;

const fields: (keyof Settings)[] = ["defaultMode", "claudePath", "codexPath"];

export async function persistSettings(change: Partial<Settings>): Promise<SettingsErrors> {
  const current = settingsStore.get();
  if (!current) {
    return {};
  }

  try {
    await saveSettings({ ...current, ...change });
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
