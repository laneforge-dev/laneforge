import { useEffect, useState } from "react";
import { formatProblem, t } from "@/i18n";
import { ApiError } from "../../../api/apiError";
import type { AgentMedia } from "../../../api/types/media";
import { requireClient } from "../../../state/stores";
import { exceedsPreviewLimit, isTextPreview, previewLimits, type MediaPreviewKind } from "./mediaPreviewKind";

type MediaContentState =
  | { status: "loading" }
  | { status: "text"; text: string }
  | { status: "url"; url: string }
  | { status: "unsupported" }
  | { status: "tooLarge" }
  | { status: "missing" }
  | { status: "failed"; message: string };

const fileMissingCode = "Media.FileMissing";

function initialState(media: AgentMedia, kind: MediaPreviewKind): MediaContentState {
  if (kind === "none") {
    return { status: "unsupported" };
  }
  if (media.missing) {
    return { status: "missing" };
  }
  if (exceedsPreviewLimit(kind, media.sizeBytes)) {
    return { status: "tooLarge" };
  }
  return { status: "loading" };
}

function failureState(error: unknown): MediaContentState {
  if (error instanceof ApiError) {
    return error.errorCode === fileMissingCode ? { status: "missing" } : { status: "failed", message: formatProblem(error) };
  }

  return { status: "failed", message: t("agent.media.previewFailed") };
}

function typedBlob(blob: Blob, kind: MediaPreviewKind, mediaType: string): Blob {
  const type = kind === "pdf" ? "application/pdf" : blob.type && blob.type !== "application/octet-stream" ? blob.type : mediaType;
  return blob.type === type ? blob : new Blob([blob], { type });
}

export function useMediaContent(media: AgentMedia, kind: MediaPreviewKind): MediaContentState {
  const [state, setState] = useState<MediaContentState>(() => initialState(media, kind));

  useEffect(() => {
    const initial = initialState(media, kind);
    setState(initial);
    if (initial.status !== "loading" || kind === "image") {
      return;
    }

    let active = true;
    let url: string | null = null;
    const load = async (): Promise<MediaContentState> => {
      const blob = await requireClient().getAgentMediaContent(media.sessionId, media.id);
      if (blob.size > previewLimits[kind]) {
        return { status: "tooLarge" };
      }
      if (isTextPreview(kind)) {
        return { status: "text", text: await blob.text() };
      }
      url = URL.createObjectURL(typedBlob(blob, kind, media.mediaType));
      return { status: "url", url };
    };

    load().then(
      (next) => {
        if (active) {
          setState(next);
        } else if (next.status === "url") {
          URL.revokeObjectURL(next.url);
        }
      },
      (error: unknown) => active && setState(failureState(error))
    );

    return () => {
      active = false;
      if (url) {
        URL.revokeObjectURL(url);
      }
    };
  }, [media.sessionId, media.id, media.missing, media.sizeBytes, media.mediaType, kind]);

  return state;
}
