import { useMemo } from "react";
import { CodeBlock } from "@/components/Code";
import { splitLines } from "../../../../domain/timeline/tools/diffLines";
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
      <CodeBlock aria-label={label} className="max-h-none [word-break:break-word]">
        {limit.visible === lines.length ? lines.join("\n") : lines.slice(0, limit.visible).join("\n")}
      </CodeBlock>
      <LineLimitFooter limit={limit} total={lines.length} />
    </div>
  );
}
