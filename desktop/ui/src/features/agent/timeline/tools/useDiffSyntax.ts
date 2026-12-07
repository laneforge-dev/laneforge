import { useEffect, useState } from "react";
import type { DiffLine } from "./DiffLine";
import { highlightDiff } from "./highlightDiff";
import { loadSyntaxTokenizer } from "./loadSyntaxTokenizer";
import type { SyntaxSegment } from "./SyntaxSegment";

interface HighlightedDiff {
  lines: DiffLine[];
  segments: SyntaxSegment[][];
}

export function useDiffSyntax(lines: DiffLine[], path: string): SyntaxSegment[][] | null {
  const [highlighted, setHighlighted] = useState<HighlightedDiff | null>(null);
  useEffect(() => {
    if (lines.length === 0) {
      return;
    }

    let active = true;
    loadSyntaxTokenizer(path)
      .then((tokenize) => {
        if (active && tokenize) {
          setHighlighted({ lines, segments: highlightDiff(lines, tokenize) });
        }
      })
      .catch(() => undefined);
    return () => {
      active = false;
    };
  }, [lines, path]);
  return highlighted?.lines === lines ? highlighted.segments : null;
}
