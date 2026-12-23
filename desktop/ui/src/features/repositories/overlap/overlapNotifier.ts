import { isTauri } from "../../../api/hostConnection";
import type { Overlap } from "../../../api/types/radar";
import { t } from "@/i18n";

export async function notifyOverlaps(repositoryName: string, overlaps: Overlap[]): Promise<void> {
  if (overlaps.length === 0 || !isTauri() || document.hasFocus()) {
    return;
  }

  const { isPermissionGranted, requestPermission, sendNotification } = await import("@tauri-apps/plugin-notification");
  let granted = await isPermissionGranted();
  if (!granted) {
    granted = (await requestPermission()) === "granted";
  }

  if (!granted) {
    return;
  }

  const first = overlaps[0];
  const lanes = first.lanes.map((lane) => lane.laneName).join(", ");
  sendNotification({
    title: t("radar.notify.title", { repository: repositoryName }),
    body:
      overlaps.length === 1
        ? t("radar.notify.one", { path: first.path, lanes })
        : t("radar.notify.many", { path: first.path, count: overlaps.length - 1 })
  });
}
