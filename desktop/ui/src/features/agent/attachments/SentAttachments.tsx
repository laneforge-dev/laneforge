import { useEffect, useState } from "react";
import { FileText, ImageOff } from "lucide-react";
import type { AgentAttachment } from "../../../api/types/agents";
import { requireClient } from "../../../state/stores";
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

export function sentAsFileHint(attachment: AgentAttachment): string | null {
  const nativeCandidate = attachment.kind === "Image" || attachment.mediaType === "application/pdf";
  return nativeCandidate && attachment.delivery === "Path" ? "sent as file" : null;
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
      <button
        type="button"
        aria-label={`Preview ${attachment.name}`}
        disabled={!src}
        title={hint ? `${attachment.name} (${hint}: the agent read it from disk)` : attachment.name}
        onClick={() => src && onOpen({ name: attachment.name, src, detail: describe(attachment) })}
        className="relative grid size-20 cursor-zoom-in place-items-center overflow-hidden rounded-sm border border-line bg-surface disabled:cursor-default"
      >
        {src ? (
          <img src={src} alt={attachment.name} className="absolute inset-0 size-full object-cover" />
        ) : failed ? (
          <ImageOff className="size-4 text-muted-foreground" aria-hidden="true" />
        ) : null}
      </button>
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
      <ul aria-label="Attached files" className="m-0 mt-2 flex list-none flex-wrap justify-end gap-2 p-0">
        {attachments.map((attachment) =>
          attachment.kind === "Image" ? (
            <SentImage key={attachment.id} sessionId={sessionId} attachment={attachment} onOpen={setPreview} />
          ) : (
            <li
              key={attachment.id}
              className="flex h-12 max-w-[260px] items-center gap-2 rounded-sm border border-line bg-surface px-2.5"
            >
              <FileText className="size-4 flex-none text-muted-foreground" aria-hidden="true" />
              <span className="grid min-w-0 leading-4">
                <span className="truncate text-[13px] text-text">{attachment.name}</span>
                <span className="truncate text-[11px] text-muted-foreground">{describe(attachment)}</span>
              </span>
            </li>
          )
        )}
      </ul>
      <AttachmentPreviewDialog image={preview} onClose={() => setPreview(null)} />
    </>
  );
}
