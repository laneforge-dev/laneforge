import { useEffect, useState } from "react";
import { Chip } from "@/components/Chip";
import { Hint } from "@/components/Hint";
import { FileText, ImageOff } from "lucide-react";
import { Button } from "@/components/ui/button";
import { t } from "@/i18n";
import type { AgentAttachment } from "../../api/types/agents";
import { requireClient } from "../../state/stores";
import { formatSize } from "./attachmentFiles";
import { AttachmentPreviewDialog, type PreviewImage } from "./AttachmentPreviewDialog";

interface SentAttachmentsProps {
  sessionId: string;
  attachments: AgentAttachment[];
}

const imageUrls = new Map<string, Promise<string>>();

function loadImageUrl(sessionId: string, attachmentId: string): Promise<string> {
  const key = `${sessionId}/${attachmentId}`;
  let url = imageUrls.get(key);
  if (!url) {
    url = requireClient()
      .getAgentAttachment(sessionId, attachmentId)
      .then((blob) => URL.createObjectURL(blob));
    url.catch(() => imageUrls.delete(key));
    imageUrls.set(key, url);
  }

  return url;
}

function sentAsFileHint(attachment: AgentAttachment): string | null {
  const nativeCandidate = attachment.kind === "Image" || attachment.mediaType === "application/pdf";
  return nativeCandidate && attachment.delivery === "Path" ? t("attachments.sentAsFile") : null;
}

function describe(attachment: AgentAttachment): string {
  const hint = sentAsFileHint(attachment);
  return hint ? `${formatSize(attachment.sizeBytes)} · ${hint}` : formatSize(attachment.sizeBytes);
}

function SentImage({ sessionId, attachment, onOpen }: { sessionId: string; attachment: AgentAttachment; onOpen: (image: PreviewImage) => void }) {
  const [src, setSrc] = useState<string | null>(null);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let active = true;
    try {
      loadImageUrl(sessionId, attachment.id).then(
        (url) => active && setSrc(url),
        () => active && setFailed(true)
      );
    } catch {
      setFailed(true);
    }
    return () => {
      active = false;
    };
  }, [sessionId, attachment.id]);

  const hint = sentAsFileHint(attachment);
  return (
    <li className="relative">
      <Hint label={hint ? t("attachments.sentAsFileTitle", { name: attachment.name, hint }) : attachment.name}>
        <Button
          type="button"
          variant="ghost"
          aria-label={t("attachments.preview", { name: attachment.name })}
          disabled={!src}
          onClick={() => src && onOpen({ name: attachment.name, src, detail: describe(attachment) })}
          className="relative grid size-20 min-h-0 cursor-zoom-in place-items-center overflow-hidden rounded-md bg-raised p-0 hover:shadow-none active:scale-100 disabled:cursor-default disabled:opacity-100"
        >
          {src ? (
            <img src={src} alt={attachment.name} className="absolute inset-0 size-full object-cover" />
          ) : failed ? (
            <ImageOff className="size-4 text-muted-foreground" aria-hidden="true" />
          ) : null}
        </Button>
      </Hint>
      {hint && (
        <span className="absolute right-1 bottom-1 rounded-xs bg-[color-mix(in_srgb,var(--bg)_80%,transparent)] px-1 text-[10px] text-muted-foreground">
          {hint}
        </span>
      )}
    </li>
  );
}

export function SentAttachments({ sessionId, attachments }: SentAttachmentsProps) {
  const [preview, setPreview] = useState<PreviewImage | null>(null);

  if (attachments.length === 0) {
    return null;
  }

  return (
    <>
      <ul aria-label={t("attachments.sentList")} className="m-0 mt-2 flex list-none flex-wrap justify-end gap-2 p-0">
        {attachments.map((attachment) =>
          attachment.kind === "Image" ? (
            <SentImage key={attachment.id} sessionId={sessionId} attachment={attachment} onOpen={setPreview} />
          ) : (
            <li key={attachment.id} className="flex max-w-[260px] min-w-0">
              <Chip icon={<FileText className="size-3.5 flex-none text-muted-foreground" aria-hidden="true" />}>
                <span>{attachment.name}</span>
                <span className="sr-only">, </span>
                <span className="ml-1.5 text-muted-foreground">{describe(attachment)}</span>
              </Chip>
            </li>
          )
        )}
      </ul>
      <AttachmentPreviewDialog image={preview} onClose={() => setPreview(null)} />
    </>
  );
}
