import { open } from "@tauri-apps/plugin-dialog";
import { isTauri } from "../../api/hostConnection";

export async function pickFile(title: string): Promise<string | null> {
  if (!isTauri()) {
    return window.prompt(title)?.trim() || null;
  }

  const selected = await open({ directory: false, multiple: false, title });
  return typeof selected === "string" ? selected : null;
}
