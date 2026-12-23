import { open } from "@tauri-apps/plugin-dialog";
import { isTauri } from "../api/hostConnection";
import { t } from "@/i18n";
import { askForFolderPath } from "./folderPathRequest";

interface FolderPrompt {
  title: string;
  prompt: string;
}

function repositoryPrompt(): FolderPrompt {
  return { title: t("repositories.add.pickerTitle"), prompt: t("repositories.add.pickerPrompt") };
}

export async function pickFolder({ title, prompt }: FolderPrompt = repositoryPrompt()): Promise<string | null> {
  if (!isTauri()) {
    return askForFolderPath(title, prompt);
  }

  try {
    const selected = await open({ directory: true, multiple: false, title });
    return typeof selected === "string" ? selected : null;
  } catch {
    return askForFolderPath(title, prompt);
  }
}
