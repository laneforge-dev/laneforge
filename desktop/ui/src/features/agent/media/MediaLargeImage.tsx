import { useRef } from "react";
import { ImageOff } from "lucide-react";
import { cn } from "@/lib/utils";
import { useMediaImage } from "./useMediaImage";

interface MediaLargeImageProps {
  sessionId: string;
  mediaId: string;
  name: string;
  onOpen?: () => void;
  className?: string;
}

export function MediaLargeImage({ sessionId, mediaId, name, onOpen, className }: MediaLargeImageProps) {
  const target = useRef<HTMLDivElement>(null);
  const { src, failed } = useMediaImage(sessionId, mediaId, target);
  const image = src ? <img src={src} alt={name} className="mx-auto block max-h-full max-w-full rounded-sm object-contain" /> : null;
  return (
    <div ref={target} className={cn("grid min-h-24 min-w-0 place-items-center", className)}>
      {image && onOpen ? (
        <button type="button" aria-label={`Open ${name}`} onClick={onOpen} className="max-h-full max-w-full cursor-zoom-in bg-transparent p-0">
          {image}
        </button>
      ) : image ? (
        image
      ) : failed ? (
        <span className="flex items-center gap-2 text-muted-foreground">
          <ImageOff className="size-4" aria-hidden="true" />
          The image could not be loaded.
        </span>
      ) : (
        <span className="text-muted-foreground" role="status">
          Loading image…
        </span>
      )}
    </div>
  );
}
