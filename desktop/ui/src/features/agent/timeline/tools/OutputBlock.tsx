import { useMemo } from "react";
import { codeBlockClass } from "./codeBlockClass";
import { splitLines } from "./diffLines";
import { LineLimitFooter } from "./LineLimitFooter";
import { PREVIEW_LINES, useLineLimit } from "./useLineLimit";

interface OutputBlockProps {
  text: string;
  label: string;
  previewLines?: number;
}

export function OutputBlock({ text, label, previewLines = PREVIEW_LINES }: OutputBlockProps) {
  const lines = useMemo(() => splitLines(text), [text]);
  const limit = useLineLimit(lines.length, previewLines);
  return (
    <div className="mt-2 min-w-0">
      <pre className={codeBlockClass} aria-label={label}>
        {limit.visible === lines.length ? lines.join("\n") : lines.slice(0, limit.visible).join("\n")}
      </pre>
      <LineLimitFooter limit={limit} total={lines.length} />
    </div>
  );
}
