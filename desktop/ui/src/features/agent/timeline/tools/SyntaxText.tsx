import type { SyntaxSegment } from "../../../../domain/syntax/SyntaxSegment";
import type { SyntaxTone } from "../../../../domain/syntax/SyntaxTone";

const toneClass: Record<SyntaxTone, string> = {
  keyword: "text-(--syntax-keyword)",
  function: "text-(--syntax-function)",
  type: "text-(--syntax-type)",
  string: "text-(--syntax-string)",
  number: "text-(--syntax-number)",
  comment: "text-(--syntax-comment) italic",
  punctuation: "text-muted-foreground",
  heading: "text-(--syntax-keyword) font-semibold"
};

interface SyntaxTextProps {
  segments: SyntaxSegment[];
}

export function SyntaxText({ segments }: SyntaxTextProps) {
  return segments.map((segment, index) =>
    segment.tone ? (
      <span key={index} data-syntax={segment.tone} className={toneClass[segment.tone]}>
        {segment.text}
      </span>
    ) : (
      segment.text
    )
  );
}
