import { useState, type ReactNode } from "react";
import { ImageOff, LoaderCircle, Sparkles } from "lucide-react";
import type { AgentMediaReference } from "../../../api/types/media";
import { Button } from "@/components/ui/button";
import { t } from "@/i18n";
import { MediaLargeImage } from "../media/MediaLargeImage";
import { useMediaViewer } from "../media/useMediaViewer";
import { formatResetTime } from "./formatResetTime";
import { readImageGeneration } from "./readImageGeneration";
import { StatusIcon } from "@/components/StatusIcon";

interface GeneratedImageCardProps {
  resultData: string | null;
  isError: boolean;
  media: AgentMediaReference[];
}

export function GeneratedImageCard({ resultData, isError, media }: GeneratedImageCardProps) {
  const viewer = useMediaViewer();
  const [promptOpen, setPromptOpen] = useState(false);
  const generation = readImageGeneration(resultData, isError, media);

  const shell = (children: ReactNode) => (
    <figure
      aria-label={t("agent.timeline.image.label")}
      className="m-0 grid w-full min-w-0 gap-2 rounded-lg bg-raised/60 p-3"
    >
      {children}
    </figure>
  );

  switch (generation.state) {
    case "inProgress":
      return shell(
        <p role="status" className="m-0 flex items-center gap-2 text-muted-foreground">
          <LoaderCircle className="size-4 animate-spin motion-reduce:animate-none" aria-hidden="true" />
          {t("agent.timeline.image.generating")}
        </p>
      );
    case "done":
      return shell(
        <>
          {viewer ? (
            <MediaLargeImage
              sessionId={viewer.sessionId}
              mediaId={generation.image.id}
              name={generation.image.name}
              onOpen={() => viewer.open(generation.image.id)}
              className="max-h-[420px]"
            />
          ) : null}
          {generation.revisedPrompt && (
            <figcaption className="text-xs text-muted-foreground">
              <Button
                variant="ghost"
                aria-expanded={promptOpen}
                onClick={() => setPromptOpen(!promptOpen)}
                className="flex min-h-0 items-center gap-1 border-0 bg-transparent p-0 text-xs font-normal text-muted-foreground hover:text-text hover:shadow-none"
              >
                <Sparkles className="size-3" aria-hidden="true" />
                {promptOpen ? t("agent.timeline.image.hidePrompt") : t("agent.timeline.image.showPrompt")}
              </Button>
              {promptOpen && <p className="selectable m-0 mt-1 whitespace-pre-wrap">{generation.revisedPrompt}</p>}
            </figcaption>
          )}
        </>
      );
    case "usageLimit":
      return shell(
        <p className="m-0 flex items-center gap-2 text-muted-foreground">
          <StatusIcon tone="warning" icon={ImageOff} className="size-4" />
          {generation.resetsAt === null ? t("agent.timeline.image.usageLimit") : t("agent.timeline.image.usageLimitResets", { time: formatResetTime(generation.resetsAt) })}
        </p>
      );
    case "noImage":
      return shell(
        <p className="m-0 flex items-center gap-2 text-muted-foreground">
          <StatusIcon tone="warning" icon={ImageOff} className="size-4" />
          {t("agent.timeline.image.noImage")}
        </p>
      );
    case "failed":
      return shell(
        <p className="m-0 flex items-center gap-2 text-muted-foreground">
          <StatusIcon tone="error" icon={ImageOff} className="size-4" />
          {t("agent.timeline.image.failed")}
        </p>
      );
  }
}
