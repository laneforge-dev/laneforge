import { formatProblem, t } from "@/i18n";
import { ApiError } from "../../api/apiError";
import { useCallback, useEffect, useRef, useState } from "react";
import type { AgentAttachmentKind } from "../../api/types/agents";
import { requireClient } from "../../state/stores";
import { canPreview, guessKind, rejectionReason } from "./attachmentFiles";

type ComposerAttachmentStatus = "uploading" | "ready" | "rejected";

export interface ComposerAttachment {
  localId: string;
  name: string;
  mediaType: string;
  sizeBytes: number;
  kind: AgentAttachmentKind;
  previewUrl: string | null;
  status: ComposerAttachmentStatus;
  error: string | null;
  uploadedId: string | null;
}

export interface AttachmentsController {
  items: ComposerAttachment[];
  readyIds: string[];
  uploading: boolean;
  add: (files: File[]) => void;
  remove: (localId: string) => void;
  sent: () => void;
}

let nextLocalId = 0;

function previewUrlFor(file: File): string | null {
  return canPreview(file.type) && typeof URL.createObjectURL === "function" ? URL.createObjectURL(file) : null;
}

function release(item: ComposerAttachment): void {
  if (item.previewUrl && typeof URL.revokeObjectURL === "function") {
    URL.revokeObjectURL(item.previewUrl);
  }
}

function deleteStaged(uploadedId: string): void {
  try {
    void requireClient()
      .deleteAttachment(uploadedId)
      .catch(() => undefined);
  } catch {
    return;
  }
}

function failure(error: unknown, file: File): string {
  return error instanceof ApiError ? formatProblem(error) : t("attachments.rejected.failed", { name: file.name });
}

export function useAttachments(scope = ""): AttachmentsController {
  const [items, setItems] = useState<ComposerAttachment[]>([]);
  const current = useRef<ComposerAttachment[]>([]);

  const commit = useCallback((next: ComposerAttachment[]) => {
    current.current = next;
    setItems(next);
  }, []);

  const update = useCallback(
    (localId: string, patch: Partial<ComposerAttachment>) =>
      commit(current.current.map((item) => (item.localId === localId ? { ...item, ...patch } : item))),
    [commit]
  );

  const upload = useCallback(
    async (localId: string, file: File) => {
      try {
        const uploaded = await requireClient().uploadAttachment(file);
        if (!current.current.some((item) => item.localId === localId)) {
          deleteStaged(uploaded.id);
          return;
        }

        update(localId, { status: "ready", uploadedId: uploaded.id, kind: uploaded.kind, mediaType: uploaded.mediaType });
      } catch (error) {
        update(localId, { status: "rejected", error: failure(error, file) });
      }
    },
    [update]
  );

  const add = useCallback(
    (files: File[]) => {
      const accepted = current.current.filter((item) => item.status !== "rejected");
      let acceptedCount = accepted.length;
      let acceptedBytes = accepted.reduce((sum, item) => sum + item.sizeBytes, 0);
      const added: ComposerAttachment[] = [];
      const uploads: [string, File][] = [];

      for (const file of files) {
        const reason = rejectionReason(file, acceptedCount, acceptedBytes);
        const localId = `attachment-${++nextLocalId}`;
        const mediaType = file.type || "application/octet-stream";
        added.push({
          localId,
          name: file.name,
          mediaType,
          sizeBytes: file.size,
          kind: guessKind(mediaType),
          previewUrl: reason ? null : previewUrlFor(file),
          status: reason ? "rejected" : "uploading",
          error: reason,
          uploadedId: null
        });
        if (!reason) {
          acceptedCount += 1;
          acceptedBytes += file.size;
          uploads.push([localId, file]);
        }
      }

      commit([...current.current, ...added]);
      for (const [localId, file] of uploads) {
        void upload(localId, file);
      }
    },
    [commit, upload]
  );

  const remove = useCallback(
    (localId: string) => {
      const item = current.current.find((candidate) => candidate.localId === localId);
      if (!item) {
        return;
      }

      release(item);
      if (item.uploadedId) {
        deleteStaged(item.uploadedId);
      }
      commit(current.current.filter((candidate) => candidate.localId !== localId));
    },
    [commit]
  );

  const sent = useCallback(() => {
    const done = current.current.filter((item) => item.status !== "uploading");
    done.forEach(release);
    commit(current.current.filter((item) => item.status === "uploading"));
  }, [commit]);

  useEffect(
    () => () => {
      for (const item of current.current) {
        release(item);
        if (item.uploadedId) {
          deleteStaged(item.uploadedId);
        }
      }
      current.current = [];
      setItems([]);
    },
    [scope]
  );

  return {
    items,
    readyIds: items.flatMap((item) => (item.status === "ready" && item.uploadedId ? [item.uploadedId] : [])),
    uploading: items.some((item) => item.status === "uploading"),
    add,
    remove,
    sent
  };
}
