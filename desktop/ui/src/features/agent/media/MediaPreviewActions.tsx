import { Copy, ExternalLink, FolderOpen } from "lucide-react";
import { HeaderAction } from "@/components/HeaderAction";
import { t } from "@/i18n";
import { comboKeys, copyOutputPathShortcut, openOutputShortcut } from "@/components/keyboard/shortcutKeys";
import type { AgentMedia } from "../../../api/types/media";
import { copyMediaPath, openMedia, revealMedia } from "./mediaActions";

export function MediaPreviewActions({ media }: { media: AgentMedia }) {
  return (
    <div className="flex flex-none items-center gap-0.5">
      <HeaderAction
        label={t("agent.media.open")}
        icon={<ExternalLink aria-hidden="true" />}
        keys={comboKeys(openOutputShortcut)}
        onClick={() => void openMedia(media.sessionId, media)}
      />
      <HeaderAction
        label={t("agent.media.showInFolder")}
        icon={<FolderOpen aria-hidden="true" />}
        onClick={() => void revealMedia(media.sessionId, media)}
      />
      <HeaderAction
        label={t("agent.media.copyPath")}
        icon={<Copy aria-hidden="true" />}
        keys={comboKeys(copyOutputPathShortcut)}
        disabled={!media.path}
        onClick={() => void copyMediaPath(media)}
      />
    </div>
  );
}
