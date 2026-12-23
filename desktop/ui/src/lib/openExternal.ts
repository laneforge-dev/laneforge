import { invoke } from "@tauri-apps/api/core";
import { isTauri } from "../api/hostConnection";

export async function openExternal(url: string): Promise<void> {
  if (!/^(https?:\/\/|mailto:)/i.test(url)) {
    return;
  }

  if (isTauri()) {
    await invoke("plugin:shell|open", { path: url });
    return;
  }

  window.open(url, "_blank", "noopener,noreferrer");
}
