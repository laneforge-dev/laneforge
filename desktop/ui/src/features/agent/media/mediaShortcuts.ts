import type { KeyboardEvent } from "react";
import { matchesShortcut } from "../../../app/appCommands";
import { copyOutputPathShortcut, openOutputShortcut } from "@/components/keyboard/shortcutKeys";
import type { AgentMedia } from "../../../api/types/media";
import { copyMediaPath, openMedia } from "./mediaActions";

export function runMediaShortcut(event: KeyboardEvent, media: AgentMedia | null): boolean {
  if (!media || event.repeat) {
    return false;
  }

  if (matchesShortcut(event.nativeEvent, openOutputShortcut)) {
    void openMedia(media.sessionId, media);
    return true;
  }

  if (matchesShortcut(event.nativeEvent, copyOutputPathShortcut) && media.path) {
    void copyMediaPath(media);
    return true;
  }

  return false;
}
