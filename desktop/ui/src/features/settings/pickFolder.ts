import { open } from "@tauri-apps/plugin-dialog";
import { isTauri } from "../../api/hostConnection";

export async function pickFolder(): Promise<string | null> {
  if (!isTauri()) {
    return window.prompt("Absolute path of the repository")?.trim() || null;
  }

  const selected = await open({ directory: true, multiple: false, title: "Add Repository" });
  return typeof selected === "string" ? selected : null;
}
