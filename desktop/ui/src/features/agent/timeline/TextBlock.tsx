import { useMemo, type ComponentPropsWithoutRef, type ReactNode } from "react";
import type { Components } from "react-markdown";
import type { AgentMediaReference } from "../../../api/types/media";
import { MarkdownText } from "../../../components/MarkdownText";
import { MediaFileChip } from "../media/MediaFileChip";
import { useMediaViewer } from "../media/useMediaViewer";
import { findMention, remarkMentionedPaths } from "./mentionedPaths";

interface TextBlockProps {
  text: string;
  meta: string;
  media?: AgentMediaReference[];
}

const noMedia: AgentMediaReference[] = [];

function plainText(children: ReactNode): string {
  if (typeof children === "string" || typeof children === "number") {
    return String(children);
  }

  return Array.isArray(children) ? children.map(plainText).join("") : "";
}

export function TextBlock({ text, meta, media = noMedia }: TextBlockProps) {
  const viewer = useMediaViewer();
  const sessionId = viewer?.sessionId ?? null;
  const markdown = useMemo(() => {
    if (!sessionId || !media.some((entry) => entry.sources.includes("Mentioned"))) {
      return null;
    }

    const chip = (reference: AgentMediaReference, label: string) => (
      <MediaFileChip inline sessionId={sessionId} media={reference} label={label} />
    );
    const components: Components = {
      code: ({ className, children, ...rest }: ComponentPropsWithoutRef<"code"> & { node?: unknown; "data-media-id"?: string }) => {
        const label = plainText(children);
        const marked = rest["data-media-id"];
        const reference = marked
          ? media.find((entry) => entry.id === marked)
          : !className && !label.includes("\n")
            ? findMention(label, media)
            : null;
        return reference ? chip(reference, label) : <code className={className}>{children}</code>;
      },
      a: ({ href, children }: ComponentPropsWithoutRef<"a">) => {
        const label = plainText(children);
        const reference = (href ? findMention(safeDecode(href), media) : null) ?? findMention(label, media);
        return reference ? (
          chip(reference, label || reference.name)
        ) : (
          <span className="markdown__link" title={href}>
            {children}
          </span>
        );
      }
    };
    return { components, plugins: [remarkMentionedPaths(media)] };
  }, [media, sessionId]);

  return (
    <article className="w-fit max-w-[min(72%,760px)] min-w-0 rounded-[var(--r-md)] border border-line bg-surface px-4 py-3 [overflow-wrap:anywhere] max-[780px]:max-w-[92%]">
      <small className="mb-1 block text-muted-foreground">{meta}</small>
      <MarkdownText text={text} components={markdown?.components} remarkPlugins={markdown?.plugins} />
    </article>
  );
}

function safeDecode(value: string): string {
  try {
    return decodeURI(value);
  } catch {
    return value;
  }
}
