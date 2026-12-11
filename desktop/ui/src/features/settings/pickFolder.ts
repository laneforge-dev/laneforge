import { open } from "@tauri-apps/plugin-dialog";
import { isTauri } from "../../api/hostConnection";

export interface FolderPrompt {
  title: string;
  prompt: string;
}

const repositoryPrompt: FolderPrompt = { title: "Add Repository", prompt: "Absolute path of the repository" };

export async function pickFolder({ title, prompt }: FolderPrompt = repositoryPrompt): Promise<string | null> {
  if (!isTauri()) {
    return window.prompt(prompt)?.trim() || null;
  }

  const selected = await open({ directory: true, multiple: false, title });
  return typeof selected === "string" ? selected : null;
}
