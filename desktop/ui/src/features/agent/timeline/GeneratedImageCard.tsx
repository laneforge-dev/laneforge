import { useState, type ReactNode } from "react";
import { ImageOff, LoaderCircle, Sparkles } from "lucide-react";
import type { AgentMediaReference } from "../../../api/types/media";
import { MediaLargeImage } from "../media/MediaLargeImage";
import { useMediaViewer } from "../media/useMediaViewer";
import { formatResetTime } from "./formatResetTime";
import { readImageGeneration } from "./readImageGeneration";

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
      aria-label="Generated image"
      className="m-0 grid w-[min(82%,640px)] min-w-0 gap-2 rounded-[var(--r-md)] border border-line bg-surface p-3 max-[780px]:w-[92%]"
    >
      {children}
    </figure>
  );

  switch (generation.state) {
    case "inProgress":
      return shell(
        <p role="status" className="m-0 flex items-center gap-2 text-muted-foreground">
          <LoaderCircle className="size-4 animate-spin motion-reduce:animate-none" aria-hidden="true" />
          Generating image…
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
              <button
                type="button"
                aria-expanded={promptOpen}
                onClick={() => setPromptOpen(!promptOpen)}
                className="flex cursor-pointer items-center gap-1 bg-transparent p-0 text-muted-foreground hover:text-text"
              >
                <Sparkles className="size-3" aria-hidden="true" />
                {promptOpen ? "Hide prompt" : "Show prompt"}
              </button>
              {promptOpen && <p className="selectable m-0 mt-1 whitespace-pre-wrap">{generation.revisedPrompt}</p>}
            </figcaption>
          )}
        </>
      );
    case "usageLimit":
      return shell(
        <p className="m-0 flex items-center gap-2 text-warn">
          <ImageOff className="size-4" aria-hidden="true" />
          {generation.resetsAt === null ? "Usage limit reached" : `Usage limit reached, resets at ${formatResetTime(generation.resetsAt)}`}
        </p>
      );
    case "noImage":
      return shell(
        <p className="m-0 flex items-center gap-2 text-warn">
          <ImageOff className="size-4" aria-hidden="true" />
          No image saved
        </p>
      );
    case "failed":
      return shell(
        <p className="m-0 flex items-center gap-2 text-warn">
          <ImageOff className="size-4" aria-hidden="true" />
          Image generation failed
        </p>
      );
  }
}
