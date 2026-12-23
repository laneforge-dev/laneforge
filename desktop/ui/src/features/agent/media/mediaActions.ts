import { toast } from "sonner";
import { ApiError } from "../../../api/apiError";
import { requireClient } from "../../../state/stores";
import type { MediaTarget } from "./MediaTarget";
import { t } from "@/i18n";

function failure(error: unknown, fallback: string): void {
  if (error instanceof ApiError && error.errorCode === "Media.FileMissing") {
    toast.error(t("agent.media.missingToast"));
    return;
  }

  toast.error(error instanceof Error && error.message ? error.message : fallback);
}

export async function openMedia(sessionId: string, media: MediaTarget): Promise<void> {
  try {
    await requireClient().openAgentMedia(sessionId, media.id);
  } catch (error) {
    failure(error, t("agent.media.openFailed", { name: media.name }));
  }
}

export async function revealMedia(sessionId: string, media: MediaTarget): Promise<void> {
  try {
    await requireClient().revealAgentMedia(sessionId, media.id);
  } catch (error) {
    failure(error, t("agent.media.revealFailed", { name: media.name }));
  }
}

export async function copyMediaPath(media: MediaTarget): Promise<void> {
  if (!media.path) {
    return;
  }

  try {
    await navigator.clipboard.writeText(media.path);
    toast.success(t("radar.lanes.copied"));
  } catch {
    toast.error(t("radar.lanes.copyFailed"));
  }
}
