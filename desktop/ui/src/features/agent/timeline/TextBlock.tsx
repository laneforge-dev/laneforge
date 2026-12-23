import { isValidElement, useMemo, type ComponentPropsWithoutRef, type ReactNode } from "react";
import type { Components } from "react-markdown";
import type { AgentMediaReference } from "../../../api/types/media";
import { MarkdownText } from "../../../components/MarkdownText";
import { InlineCode } from "../../../components/Code";
import { cn } from "@/lib/utils";
import { MediaFileChip } from "../media/MediaFileChip";
import { useMediaViewer } from "../media/useMediaViewer";
import { ChatCodeBlock } from "./ChatCodeBlock";
import { findMention, remarkMentionedPaths } from "./mentionedPaths";

interface TextBlockProps {
  text: string;
  muted?: boolean;
  media?: AgentMediaReference[];
}

const noMedia: AgentMediaReference[] = [];

function plainText(children: ReactNode): string {
  if (typeof children === "string" || typeof children === "number") {
    return String(children);
  }

  if (isValidElement<{ children?: ReactNode }>(children)) {
    return plainText(children.props.children);
  }

  return Array.isArray(children) ? children.map(plainText).join("") : "";
}

const headingClass = "mt-2 mb-1 text-[14px]! leading-snug font-medium";

function heading(level: 1 | 2 | 3 | 4 | 5 | 6) {
  return ({ children }: ComponentPropsWithoutRef<"h1">) => {
    const Tag = `h${level}` as const;
    return <Tag className={headingClass}>{children}</Tag>;
  };
}

const baseComponents: Components = {
  pre: ({ children }: ComponentPropsWithoutRef<"pre">) => <ChatCodeBlock text={plainText(children).replace(/\n$/, "")} className="my-2" />,
  code: ({ children }: ComponentPropsWithoutRef<"code">) => <InlineCode className="text-[12px]">{children}</InlineCode>,
  h1: heading(1),
  h2: heading(2),
  h3: heading(3),
  h4: heading(4),
  h5: heading(5),
  h6: heading(6)
};

export function TextBlock({ text, muted = false, media = noMedia }: TextBlockProps) {
  const viewer = useMediaViewer();
  const sessionId = viewer?.sessionId ?? null;
  const markdown = useMemo(() => {
    if (!sessionId || !media.some((entry) => entry.sources.includes("Mentioned"))) {
      return { components: baseComponents, plugins: undefined };
    }

    const chip = (reference: AgentMediaReference, label: string) => (
      <MediaFileChip inline sessionId={sessionId} media={reference} label={label} />
    );
    const components: Components = {
      ...baseComponents,
      code: ({ className, children, ...rest }: ComponentPropsWithoutRef<"code"> & { node?: unknown; "data-media-id"?: string }) => {
        const label = plainText(children);
        const marked = rest["data-media-id"];
        const reference = marked
          ? media.find((entry) => entry.id === marked)
          : !className && !label.includes("\n")
            ? findMention(label, media)
            : null;
        return reference ? chip(reference, label) : <InlineCode className="text-[12px]">{children}</InlineCode>;
      },
      a: ({ href, children }: ComponentPropsWithoutRef<"a">) => {
        const label = plainText(children);
        const reference = (href ? findMention(safeDecode(href), media) : null) ?? findMention(label, media);
        return reference ? chip(reference, label || reference.name) : <span className="markdown__link">{children}</span>;
      }
    };
    return { components, plugins: [remarkMentionedPaths(media)] };
  }, [media, sessionId]);

  return (
    <article data-muted={muted || undefined} className={cn("w-full max-w-[72ch] min-w-0 [overflow-wrap:anywhere]", muted ? "text-muted-foreground" : "text-text")}>
      <MarkdownText text={text} components={markdown.components} remarkPlugins={markdown.plugins} />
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
