import { MarkdownText } from "../../../components/MarkdownText";

interface TextBlockProps {
  text: string;
  meta: string;
}

export function TextBlock({ text, meta }: TextBlockProps) {
  return (
    <article className="w-fit max-w-[min(72%,760px)] min-w-0 rounded-[var(--r-md)] border border-line bg-surface px-4 py-3 [overflow-wrap:anywhere] max-[780px]:max-w-[92%]">
      <small className="mb-1 block text-muted-foreground">{meta}</small>
      <MarkdownText text={text} />
    </article>
  );
}
