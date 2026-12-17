import { useState } from "react";
import { FileText, LoaderCircle, TriangleAlert, X } from "lucide-react";
import { cn } from "@/lib/utils";
import { formatSize } from "./attachmentFiles";
import { AttachmentPreviewDialog, type PreviewImage } from "./AttachmentPreviewDialog";
import type { ComposerAttachment } from "./useAttachments";

interface AttachmentTrayProps {
  items: ComposerAttachment[];
  onRemove: (localId: string) => void;
}

export function AttachmentTray({ items, onRemove }: AttachmentTrayProps) {
  const [preview, setPreview] = useState<PreviewImage | null>(null);

  if (items.length === 0) {
    return null;
  }

  return (
    <>
      <ul aria-label="Attachments" className="m-0 mb-2 flex list-none flex-wrap gap-2 p-0">
        {items.map((item) => (
          <li
            key={item.localId}
            aria-busy={item.status === "uploading" || undefined}
            className={cn(
              "group relative flex size-20 flex-none items-center justify-center overflow-hidden rounded-sm border bg-surface",
              item.status === "rejected" ? "border-warn bg-warn-soft" : "border-line-strong",
              !item.previewUrl && "flex-col gap-1 px-2 text-center"
            )}
            title={item.previewUrl ? undefined : item.name}
          >
            {item.previewUrl ? (
              <button
                type="button"
                aria-label={`Preview ${item.name}`}
                className="absolute inset-0 cursor-zoom-in"
                onClick={() => setPreview({ name: item.name, src: item.previewUrl!, detail: formatSize(item.sizeBytes) })}
              >
                <img src={item.previewUrl} alt="" className="absolute inset-0 size-full object-cover" />
              </button>
            ) : (
              <>
                {item.status === "rejected" ? (
                  <TriangleAlert className="size-4 flex-none text-warn" aria-hidden="true" />
                ) : (
                  <FileText className="size-4 flex-none text-muted-foreground" aria-hidden="true" />
                )}
                <span className="grid w-full min-w-0 leading-4">
                  <span className="truncate text-[12px] text-text">{item.name}</span>
                  <span className={cn("truncate text-[11px]", item.status === "rejected" ? "text-warn" : "text-muted-foreground")}>
                    {item.error ?? formatSize(item.sizeBytes)}
                  </span>
                </span>
              </>
            )}
            {item.status === "uploading" && (
              <span className="pointer-events-none absolute inset-0 grid place-items-center bg-[color-mix(in_srgb,var(--surface)_55%,transparent)]">
                <LoaderCircle className="size-4 animate-spin text-muted-foreground" aria-label={`Uploading ${item.name}`} />
              </span>
            )}
            <button
              type="button"
              aria-label={`Remove ${item.name}`}
              title={item.error ?? undefined}
              onClick={() => onRemove(item.localId)}
              className="absolute top-1.5 right-1.5 z-10 grid size-5 place-items-center rounded-full p-0 border border-line-strong bg-raised text-muted-foreground opacity-0 transition-opacity group-focus-within:opacity-100 group-hover:opacity-100 hover:text-text focus-visible:opacity-100"
            >
              <X className="size-3" aria-hidden="true" />
            </button>
          </li>
        ))}
      </ul>
      <AttachmentPreviewDialog image={preview} onClose={() => setPreview(null)} />
    </>
  );
}
