import { useRef } from "react";
import { ImageOff } from "lucide-react";
import { cn } from "@/lib/utils";
import { useMediaImage } from "./useMediaImage";

interface MediaThumbnailProps {
  sessionId: string;
  mediaId: string;
  name: string;
  onOpen?: () => void;
  className?: string;
}

export function MediaThumbnail({ sessionId, mediaId, name, onOpen, className }: MediaThumbnailProps) {
  const target = useRef<HTMLButtonElement>(null);
  const { src, failed } = useMediaImage(sessionId, mediaId, target);
  return (
    <button
      ref={target}
      type="button"
      aria-label={`Open ${name}`}
      title={name}
      disabled={!onOpen}
      onClick={onOpen}
      className={cn(
        "relative grid size-20 flex-none cursor-zoom-in place-items-center overflow-hidden rounded-sm border border-line bg-surface disabled:cursor-default",
        className
      )}
    >
      {src ? (
        <img src={src} alt={name} className="absolute inset-0 size-full object-cover" />
      ) : failed ? (
        <ImageOff className="size-4 text-muted-foreground" aria-hidden="true" />
      ) : null}
    </button>
  );
}
