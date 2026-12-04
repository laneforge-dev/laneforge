interface PromptBubbleProps {
  text: string;
  meta: string;
}

export function PromptBubble({ text, meta }: PromptBubbleProps) {
  return (
    <article className="selectable ml-auto w-fit max-w-[min(72%,760px)] rounded-[var(--r-md)] border border-line bg-brand-soft px-4 py-3 max-[780px]:max-w-[92%]">
      <small className="mb-1 block text-muted-foreground">
        <span className="sr-only">You: </span>
        {meta}
      </small>
      <p className="whitespace-pre-wrap [overflow-wrap:anywhere]">{text}</p>
    </article>
  );
}
