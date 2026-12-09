import { useRef } from "react";
import { ImageOff } from "lucide-react";
import type { AgentMedia } from "../../../api/types/media";
import { useMediaImage } from "./useMediaImage";

export function MediaListThumbnail({ media }: { media: AgentMedia }) {
  const target = useRef<HTMLSpanElement>(null);
  const { src, failed } = useMediaImage(media.sessionId, media.id, target);
  return (
    <span ref={target} className="relative grid size-10 flex-none place-items-center overflow-hidden rounded-xs border border-line bg-surface">
      {src ? (
        <img src={src} alt="" className="absolute inset-0 size-full object-cover" />
      ) : failed ? (
        <ImageOff className="size-3.5 text-muted-foreground" aria-hidden="true" />
      ) : null}
    </span>
  );
}
