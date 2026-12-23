import { lazy, Suspense } from "react";
import { MarkdownText } from "@/components/MarkdownText";
import { t } from "@/i18n";
import type { AgentMedia } from "../../../api/types/media";
import { MediaCsvTable } from "./MediaCsvTable";
import { MediaPreviewMessage } from "./MediaPreviewMessage";
import { MediaPreviewSkeleton } from "./MediaPreviewSkeleton";
import type { MediaPreviewKind } from "./mediaPreviewKind";
import type { MediaPreviewView } from "./MediaPreviewView";
import { useMediaContent } from "./useMediaContent";

const CodeViewer = lazy(() => import("@/components/code/CodeViewer"));

interface MediaFileBodyProps {
  media: AgentMedia;
  kind: MediaPreviewKind;
  view: MediaPreviewView;
}

function prettyJson(text: string): string {
  try {
    return JSON.stringify(JSON.parse(text), null, 2);
  } catch {
    return text;
  }
}

export function MediaFileBody({ media, kind, view }: MediaFileBodyProps) {
  const content = useMediaContent(media, kind);

  switch (content.status) {
    case "loading":
      return <MediaPreviewSkeleton />;
    case "unsupported":
      return <MediaPreviewMessage text={t("agent.media.noPreview")} />;
    case "tooLarge":
      return <MediaPreviewMessage text={t("agent.media.tooLarge")} />;
    case "missing":
      return <MediaPreviewMessage text={t("agent.media.missingFile")} />;
    case "failed":
      return <MediaPreviewMessage text={content.message} />;
    case "url":
      if (kind === "pdf") {
        return <iframe src={content.url} title={media.name} className="size-full rounded-sm border-0 bg-surface" />;
      }
      if (kind === "audio") {
        return (
          <div className="grid size-full place-items-center p-3">
            <audio controls src={content.url} aria-label={media.name} className="w-full max-w-[520px]" />
          </div>
        );
      }
      return (
        <div className="grid size-full min-h-0 place-items-center p-3">
          <video controls src={content.url} aria-label={media.name} className="max-h-full max-w-full rounded-sm" />
        </div>
      );
    case "text":
      if (kind === "markdown" && view === "rendered") {
        return (
          <div className="size-full overflow-auto px-5 py-4 text-[13px]">
            <MarkdownText text={content.text} />
          </div>
        );
      }
      if (kind === "csv" && view === "rendered") {
        return <MediaCsvTable text={content.text} name={media.name} />;
      }
      return (
        <div className="relative size-full">
          <Suspense fallback={<MediaPreviewSkeleton />}>
            <CodeViewer path={media.name} text={kind === "json" ? prettyJson(content.text) : content.text} label={t("agent.media.sourceViewer", { name: media.name })} />
          </Suspense>
        </div>
      );
  }
}
