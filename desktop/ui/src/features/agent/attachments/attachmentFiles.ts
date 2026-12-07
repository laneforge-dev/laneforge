import type { ClipboardEvent, DragEvent } from "react";
import type { AgentAttachmentKind } from "../../../api/types/agents";

const megabyte = 1024 * 1024;

export const maxFileBytes = 50 * megabyte;
export const maxFilesPerMessage = 20;
export const maxMessageBytes = 100 * megabyte;

const nativeImageTypes = new Set(["image/png", "image/jpeg", "image/gif", "image/webp"]);

export function formatSize(bytes: number): string {
  if (bytes >= megabyte) {
    return `${Number((bytes / megabyte).toFixed(1))} MB`;
  }

  if (bytes >= 1024) {
    return `${Number((bytes / 1024).toFixed(1))} KB`;
  }

  return `${bytes} B`;
}

export function guessKind(mediaType: string): AgentAttachmentKind {
  return nativeImageTypes.has(mediaType) ? "Image" : "File";
}

export function canPreview(mediaType: string): boolean {
  return mediaType.startsWith("image/");
}

export function rejectionReason(file: File, acceptedCount: number, acceptedBytes: number): string | null {
  if (file.size === 0) {
    return `${file.name} is empty.`;
  }

  if (file.size > maxFileBytes) {
    return `${file.name} is larger than ${formatSize(maxFileBytes)}, the limit for one file.`;
  }

  if (acceptedCount >= maxFilesPerMessage) {
    return `A message can carry at most ${maxFilesPerMessage} attachments.`;
  }

  if (acceptedBytes + file.size > maxMessageBytes) {
    return `Attachments of one message can be at most ${formatSize(maxMessageBytes)} in total.`;
  }

  return null;
}

export function carriesFiles(event: DragEvent): boolean {
  return Array.from(event.dataTransfer?.types ?? []).includes("Files");
}

export function pastedFiles(event: ClipboardEvent): File[] {
  return Array.from(event.clipboardData?.files ?? []);
}
