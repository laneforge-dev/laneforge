import type { SyntaxSegment } from "./SyntaxSegment";
import type { SyntaxTone } from "./SyntaxTone";

const toneClass: Record<SyntaxTone, string> = {
  keyword: "text-(--syntax-keyword)",
  type: "text-(--syntax-type)",
  string: "text-(--syntax-string)",
  number: "text-(--syntax-number)",
  comment: "text-(--syntax-comment) italic"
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
