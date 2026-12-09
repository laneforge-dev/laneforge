import { toast } from "sonner";
import { ApiError } from "../../../api/apiError";
import { requireClient } from "../../../state/stores";
import type { MediaTarget } from "./MediaTarget";

function failure(error: unknown, fallback: string): void {
  if (error instanceof ApiError && (error.status === 410 || error.errorCode === "Media.FileMissing")) {
    toast.error("File no longer exists");
    return;
  }

  toast.error(error instanceof Error && error.message ? error.message : fallback);
}

export async function openMedia(sessionId: string, media: MediaTarget): Promise<void> {
  try {
    await requireClient().openAgentMedia(sessionId, media.id);
  } catch (error) {
    failure(error, `${media.name} could not be opened.`);
  }
}

export async function revealMedia(sessionId: string, media: MediaTarget): Promise<void> {
  try {
    await requireClient().revealAgentMedia(sessionId, media.id);
  } catch (error) {
    failure(error, `${media.name} could not be shown in its folder.`);
  }
}

export async function copyMediaPath(media: MediaTarget): Promise<void> {
  if (!media.path) {
    return;
  }

  try {
    await navigator.clipboard.writeText(media.path);
    toast.success("Path copied");
  } catch {
    toast.error("The path could not be copied.");
  }
}
