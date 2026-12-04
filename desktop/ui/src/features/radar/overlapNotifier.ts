import { isPermissionGranted, requestPermission, sendNotification } from "@tauri-apps/plugin-notification";
import { isTauri } from "../../api/hostConnection";
import type { Overlap } from "../../api/types/radar";

export async function notifyOverlaps(repositoryName: string, overlaps: Overlap[]): Promise<void> {
  if (overlaps.length === 0 || !isTauri() || document.hasFocus()) {
    return;
  }

  let granted = await isPermissionGranted();
  if (!granted) {
    granted = (await requestPermission()) === "granted";
  }

  if (!granted) {
    return;
  }

  const first = overlaps[0];
  const lanes = first.lanes.map((lane) => lane.laneName).join(" and ");
  sendNotification({
    title: `New overlap in ${repositoryName}`,
    body:
      overlaps.length === 1
        ? `${first.path} is changed in ${lanes}.`
        : `${first.path} and ${overlaps.length - 1} more files are changed in more than one lane.`
  });
}
