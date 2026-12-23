import { useRef } from "react";
import { ImageOff } from "lucide-react";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { t } from "@/i18n";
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
        <Button variant="ghost" aria-label={t("agent.media.openItem", { name })} onClick={onOpen} className="block h-auto max-h-full min-h-0 max-w-full cursor-zoom-in rounded-none border-0 bg-transparent p-0 whitespace-normal hover:shadow-none active:scale-100">
          {image}
        </Button>
      ) : image ? (
        image
      ) : failed ? (
        <span className="flex items-center gap-2 text-muted-foreground">
          <ImageOff className="size-4" aria-hidden="true" />
          {t("agent.media.imageFailed")}
        </span>
      ) : (
        <span className="text-muted-foreground" role="status">
          {t("agent.media.loadingImage")}
        </span>
      )}
    </div>
  );
}
