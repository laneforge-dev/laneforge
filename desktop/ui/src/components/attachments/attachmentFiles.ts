import { t } from "@/i18n";
import type { ClipboardEvent, DragEvent } from "react";
import type { AgentAttachmentKind } from "../../api/types/agents";

const megabyte = 1024 * 1024;

const maxFileBytes = 50 * megabyte;
const maxFilesPerMessage = 20;
const maxMessageBytes = 100 * megabyte;

const nativeImageTypes = new Set(["image/png", "image/jpeg", "image/gif", "image/webp"]);

export function formatSize(bytes: number): string {
  if (bytes >= megabyte) {
    return t("attachments.size.megabytes", { size: Number((bytes / megabyte).toFixed(1)) });
  }

  if (bytes >= 1024) {
    return t("attachments.size.kilobytes", { size: Number((bytes / 1024).toFixed(1)) });
  }

  return t("attachments.size.bytes", { size: bytes });
}

export function guessKind(mediaType: string): AgentAttachmentKind {
  return nativeImageTypes.has(mediaType) ? "Image" : "File";
}

export function canPreview(mediaType: string): boolean {
  return mediaType.startsWith("image/");
}

export function rejectionReason(file: File, acceptedCount: number, acceptedBytes: number): string | null {
  if (file.size === 0) {
    return t("attachments.rejected.empty", { name: file.name });
  }

  if (file.size > maxFileBytes) {
    return t("attachments.rejected.tooLarge", { name: file.name, limit: formatSize(maxFileBytes) });
  }

  if (acceptedCount >= maxFilesPerMessage) {
    return t("attachments.rejected.tooMany", { count: maxFilesPerMessage });
  }

  if (acceptedBytes + file.size > maxMessageBytes) {
    return t("attachments.rejected.totalTooLarge", { limit: formatSize(maxMessageBytes) });
  }

  return null;
}

export function carriesFiles(event: DragEvent): boolean {
  return Array.from(event.dataTransfer?.types ?? []).includes("Files");
}

export function pastedFiles(event: ClipboardEvent): File[] {
  return Array.from(event.clipboardData?.files ?? []);
}
