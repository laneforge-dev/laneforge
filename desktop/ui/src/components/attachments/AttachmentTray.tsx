import { useRef, useState } from "react";
import { FileText, LoaderCircle, X } from "lucide-react";
import { Button } from "@/components/ui/button";
import { t } from "@/i18n";
import { useFlipList } from "@/lib/motion";
import { cn } from "@/lib/utils";
import { formatSize } from "./attachmentFiles";
import { AttachmentPreviewDialog, type PreviewImage } from "./AttachmentPreviewDialog";
import type { ComposerAttachment } from "./useAttachments";
import { StatusIcon } from "@/components/StatusIcon";

interface AttachmentTrayProps {
  items: ComposerAttachment[];
  onRemove: (localId: string) => void;
}

export function AttachmentTray({ items, onRemove }: AttachmentTrayProps) {
  const [preview, setPreview] = useState<PreviewImage | null>(null);
  const list = useRef<HTMLDivElement>(null);
  useFlipList(list, items.map((item) => item.localId).join("\n"));

  return (
    <>
      <div ref={list}>
        {items.length > 0 && (
          <ul aria-label={t("attachments.list")} className="m-0 mb-2 flex list-none flex-wrap gap-2 p-0">
            {items.map((item) => (
              <li
                key={item.localId}
                data-flip-key={item.localId}
                aria-busy={item.status === "uploading" || undefined}
                className={cn(
                  "group relative flex h-20 flex-none items-center overflow-hidden rounded-md",
                  item.status === "rejected" ? "bg-warn-soft" : "bg-raised",
                  item.previewUrl ? "w-20 justify-center" : "w-44 gap-2 py-2 pr-8 pl-2.5 text-left"
                )}
                title={item.previewUrl ? undefined : item.name}
              >
                {item.previewUrl ? (
                  <Button
                    type="button"
                    variant="ghost"
                    aria-label={t("attachments.preview", { name: item.name })}
                    className="absolute inset-0 min-h-0 cursor-zoom-in rounded-none border-0 p-0 hover:shadow-none active:scale-100"
                    onClick={() => setPreview({ name: item.name, src: item.previewUrl!, detail: formatSize(item.sizeBytes) })}
                  >
                    <img src={item.previewUrl} alt={""} className="absolute inset-0 size-full object-cover" />
                  </Button>
                ) : (
                  <>
                    {item.status === "rejected" ? (
                      <StatusIcon tone="error" className="size-4" />
                    ) : (
                      <FileText className="size-4 flex-none text-muted-foreground" aria-hidden="true" />
                    )}
                    <span className="grid min-w-0 flex-1 leading-4">
                      <span className="line-clamp-2 text-[12px] [overflow-wrap:anywhere] text-text">{item.name}</span>
                      <span className="truncate text-[11px] text-muted-foreground">
                        {item.error ?? formatSize(item.sizeBytes)}
                      </span>
                    </span>
                  </>
                )}
                {item.status === "uploading" && (
                  <span className="pointer-events-none absolute inset-0 grid place-items-center bg-[color-mix(in_srgb,var(--surface)_55%,transparent)]">
                    <LoaderCircle className="size-4 animate-spin text-muted-foreground" aria-label={t("attachments.uploading", { name: item.name })} />
                  </span>
                )}
                <Button
                  type="button"
                  variant="ghost"
                  size="icon-xs"
                  aria-label={t("attachments.remove", { name: item.name })}
                  onClick={() => onRemove(item.localId)}
                  className="absolute top-1.5 right-1.5 z-10 grid size-5 min-h-0 place-items-center rounded-md bg-surface p-0 text-muted-foreground hover:text-text hover:shadow-none active:scale-100"
                >
                  <X className="size-3" aria-hidden="true" />
                </Button>
              </li>
            ))}
          </ul>
        )}
      </div>
      <AttachmentPreviewDialog image={preview} onClose={() => setPreview(null)} />
    </>
  );
}
