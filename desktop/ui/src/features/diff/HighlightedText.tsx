import type { ComponentProps } from "react";
import { cn } from "@/lib/utils";

interface HighlightedTextProps extends Omit<ComponentProps<"mark">, "children"> {
  text: string;
  query: string;
}

export function HighlightedText({ text, query, className, ...props }: HighlightedTextProps) {
  const needle = query.trim().toLowerCase();
  if (needle === "") {
    return <>{text}</>;
  }

  const lowered = text.toLowerCase();
  const parts: Array<{ value: string; match: boolean }> = [];
  let cursor = 0;
  let index = lowered.indexOf(needle);
  while (index >= 0) {
    if (index > cursor) {
      parts.push({ value: text.slice(cursor, index), match: false });
    }
    parts.push({ value: text.slice(index, index + needle.length), match: true });
    cursor = index + needle.length;
    index = lowered.indexOf(needle, cursor);
  }
  if (cursor < text.length) {
    parts.push({ value: text.slice(cursor), match: false });
  }

  return (
    <>
      {parts.map((part, position) =>
        part.match ? (
          <mark
            key={position}
            data-slot="highlighted-text"
            className={cn("bg-transparent font-semibold text-text underline decoration-text/40 underline-offset-2", className)}
            {...props}
          >
            {part.value}
          </mark>
        ) : (
          part.value
        )
      )}
    </>
  );
}
