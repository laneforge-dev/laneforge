import { useEffect, useState } from "react";
import type { TaskAttachment } from "../../api/types/tasks";
import { requireClient } from "../../state/stores";
import { storeTask } from "./taskStore";

export interface TaskAttachmentRef {
  id: string;
  name: string;
  image: boolean;
}

const maximumPreviews = 100;
const previews = new Map<string, string>();
const staged = new Map<string, File>();
const uploadedStaged = new Map<string, TaskAttachmentRef>();

const attachmentScheme = "attachment:";

const linkPattern = /(!?\[[^\]]*\]\()attachment:([^)\s]+)\)/g;

export function attachmentMarkdown(attachment: TaskAttachmentRef): string {
  const name = attachment.name.replace(/[[\]]/g, "");
  return attachment.image ? `![${name}](${attachmentScheme}${attachment.id})` : `[${name}](${attachmentScheme}${attachment.id})`;
}

export function renderableMarkdown(text: string): string {
  return text.replace(linkPattern, (_, start: string, id: string) => `${start}#${attachmentScheme}${id})`);
}

export function attachmentIdOf(url: string | undefined): string | null {
  const prefix = `#${attachmentScheme}`;
  return url?.startsWith(prefix) ? url.slice(prefix.length) : null;
}

function attachmentPreview(id: string): string | null {
  return previews.get(id) ?? null;
}

export function isImageAttachment(attachment: TaskAttachment): boolean {
  return attachment.mediaType.startsWith("image/");
}

export function listAttachments(text: string): TaskAttachmentRef[] {
  const found = new Map<string, TaskAttachmentRef>();
  for (const match of text.matchAll(/(!?)\[([^\]]*)\]\(attachment:([^)\s]+)\)/g)) {
    found.set(match[3], { id: match[3], name: match[2], image: match[1] === "!" });
  }
  return [...found.values()];
}

function escapeRegExp(value: string): string {
  return value.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
}

export function removeAttachmentReferences(text: string, attachmentId: string): string {
  const pattern = new RegExp(`!?\\[(?:\\\\.|[^\\]\\\\])*\\]\\(${attachmentScheme}${escapeRegExp(attachmentId)}\\)`, "gi");
  const removed = text.replace(pattern, "");
  if (removed.length === text.length) {
    return text;
  }

  return removed
    .replace(/^[ \t]+$/gm, "")
    .replace(/\n{3,}/g, "\n\n")
    .replace(/^\n+|\n+$/g, "");
}

function forgetPreview(id: string): void {
  const url = previews.get(id);
  if (url) {
    URL.revokeObjectURL?.(url);
    previews.delete(id);
  }
}

function rememberPreview(id: string, file: Blob): void {
  if (!file.type.startsWith("image/") || typeof URL.createObjectURL !== "function") {
    return;
  }

  forgetPreview(id);
  previews.set(id, URL.createObjectURL(file));
  while (previews.size > maximumPreviews) {
    const oldest = previews.keys().next().value;
    if (oldest === undefined || staged.has(oldest)) {
      break;
    }
    forgetPreview(oldest);
  }
}

export function stageTaskFiles(files: File[]): Promise<TaskAttachmentRef[]> {
  return Promise.resolve(
    files.map((file) => {
      const id = crypto.randomUUID();
      staged.set(id, file);
      rememberPreview(id, file);
      return { id, name: file.name, image: file.type.startsWith("image/") };
    })
  );
}

export function discardStagedFiles(text: string): void {
  for (const reference of listAttachments(text)) {
    if (staged.delete(reference.id)) {
      forgetPreview(reference.id);
    }
    uploadedStaged.delete(reference.id);
  }
}

export function settleStagedReferences(text: string): string {
  return listAttachments(text).reduce((result, reference) => {
    const uploaded = uploadedStaged.get(reference.id);
    if (uploaded) {
      return replaceReference(result, reference.id, uploaded.id);
    }

    return staged.has(reference.id) ? removeAttachmentReferences(result, reference.id) : result;
  }, text);
}

export async function uploadTaskFiles(taskId: string, files: File[]): Promise<TaskAttachmentRef[]> {
  const uploaded: TaskAttachmentRef[] = [];
  for (const file of files) {
    const response = await requireClient().uploadTaskAttachment(taskId, file);
    storeTask(response.task);
    rememberPreview(response.attachment.id, file);
    uploaded.push({ id: response.attachment.id, name: response.attachment.name, image: isImageAttachment(response.attachment) });
  }
  return uploaded;
}

function replaceReference(text: string, from: string, to: string): string {
  return text.split(`${attachmentScheme}${from}`).join(`${attachmentScheme}${to}`);
}

export async function uploadStagedFiles(taskId: string, description: string): Promise<string> {
  let result = description;
  for (const reference of listAttachments(description)) {
    const known = uploadedStaged.get(reference.id);
    if (known) {
      result = replaceReference(result, reference.id, known.id);
      continue;
    }

    const file = staged.get(reference.id);
    if (!file) {
      continue;
    }

    const [uploaded] = await uploadTaskFiles(taskId, [file]);
    staged.delete(reference.id);
    forgetPreview(reference.id);
    uploadedStaged.set(reference.id, uploaded);
    result = replaceReference(result, reference.id, uploaded.id);
  }
  return result;
}

export async function removeTaskAttachment(taskId: string, attachmentId: string): Promise<void> {
  storeTask(await requireClient().deleteTaskAttachment(taskId, attachmentId));
  forgetPreview(attachmentId);
}

export async function downloadTaskAttachment(taskId: string, attachment: Pick<TaskAttachment, "id" | "name">): Promise<void> {
  const blob = await requireClient().getTaskAttachmentContent(taskId, attachment.id);
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = attachment.name;
  link.rel = "noopener";
  document.body.append(link);
  link.click();
  link.remove();
  setTimeout(() => URL.revokeObjectURL(url), 60_000);
}

const loading = new Map<string, Promise<string | null>>();

function loadPreview(taskId: string, attachmentId: string): Promise<string | null> {
  const known = previews.get(attachmentId);
  if (known) {
    return Promise.resolve(known);
  }

  let pending = loading.get(attachmentId);
  if (!pending) {
    pending = requireClient()
      .getTaskAttachmentContent(taskId, attachmentId)
      .then(
        (blob) => {
          rememberPreview(attachmentId, blob);
          return previews.get(attachmentId) ?? null;
        },
        () => null
      )
      .finally(() => loading.delete(attachmentId));
    loading.set(attachmentId, pending);
  }
  return pending;
}

export function useAttachmentPreview(taskId: string | undefined, attachmentId: string | null): string | null {
  const [url, setUrl] = useState(() => (attachmentId ? attachmentPreview(attachmentId) : null));

  useEffect(() => {
    if (!attachmentId) {
      setUrl(null);
      return;
    }

    const known = attachmentPreview(attachmentId);
    if (known || !taskId) {
      setUrl(known);
      return;
    }

    let current = true;
    void loadPreview(taskId, attachmentId).then((loaded) => current && setUrl(loaded));
    return () => {
      current = false;
    };
  }, [taskId, attachmentId]);

  return url;
}
