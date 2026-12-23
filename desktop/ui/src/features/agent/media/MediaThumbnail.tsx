import { useRef } from "react";
import { ImageOff } from "lucide-react";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { t } from "@/i18n";
import { useMediaImage } from "./useMediaImage";
import { Hint } from "../../../components/Hint";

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
    <Hint label={name}>
    <Button
      ref={target}
      variant="ghost"
      aria-label={t("agent.media.openItem", { name })}
      disabled={!onOpen}
      onClick={onOpen}
      className={cn(
        "relative grid size-20 min-h-0 flex-none cursor-zoom-in place-items-center overflow-hidden rounded-md bg-surface p-0 hover:shadow-none disabled:pointer-events-auto disabled:cursor-default disabled:opacity-100",
        className
      )}
    >
      {src ? (
        <img src={src} alt={name} className="absolute inset-0 size-full object-cover" />
      ) : failed ? (
        <ImageOff className="size-4 text-muted-foreground" aria-hidden="true" />
      ) : null}
    </Button>
    </Hint>
  );
}
