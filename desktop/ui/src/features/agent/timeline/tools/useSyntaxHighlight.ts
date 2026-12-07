import { useEffect, useState } from "react";
import { loadSyntaxTokenizer } from "@/features/syntax/loadSyntaxTokenizer";
import type { SyntaxSegment } from "@/features/syntax/SyntaxSegment";
import type { SyntaxTokenizer } from "@/features/syntax/SyntaxTokenizer";

interface Highlighted<T> {
  lines: T[];
  segments: SyntaxSegment[][];
}

export function useSyntaxHighlight<T>(
  lines: T[],
  path: string,
  highlight: (lines: T[], tokenize: SyntaxTokenizer) => SyntaxSegment[][]
): SyntaxSegment[][] | null {
  const [highlighted, setHighlighted] = useState<Highlighted<T> | null>(null);
  useEffect(() => {
    if (lines.length === 0) {
      return;
    }

    let active = true;
    loadSyntaxTokenizer(path)
      .then((tokenize) => {
        if (active && tokenize) {
          setHighlighted({ lines, segments: highlight(lines, tokenize) });
        }
      })
      .catch(() => undefined);
    return () => {
      active = false;
    };
  }, [lines, path, highlight]);
  return highlighted?.lines === lines ? highlighted.segments : null;
}
