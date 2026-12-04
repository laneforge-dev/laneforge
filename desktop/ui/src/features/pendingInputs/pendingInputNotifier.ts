import { isPermissionGranted, requestPermission, sendNotification } from "@tauri-apps/plugin-notification";
import { isTauri } from "../../api/hostConnection";
import type { PendingInput } from "../../api/types/pendingInputs";

export async function notifyPendingInput(input: PendingInput): Promise<void> {
  if (!isTauri() || document.hasFocus()) {
    return;
  }

  if (await isPermissionGranted() || await requestPermission() === "granted") {
    sendNotification({ title: "Laneforge · Needs you", body: input.title });
  }
}
