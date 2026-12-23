import type { SyntaxSegment } from "@/domain/syntax/SyntaxSegment";
import type { SyntaxTokenizer } from "@/domain/syntax/SyntaxTokenizer";
import type { DiffLine } from "../../../../domain/timeline/tools/DiffLine";

export function highlightDiff(lines: DiffLine[], tokenize: SyntaxTokenizer): SyntaxSegment[][] {
  const result: SyntaxSegment[][] = lines.map((line) => [{ text: line.text, tone: null }]);
  const sides: DiffLine["kind"][][] = [
    ["context", "remove"],
    ["context", "add"]
  ];
  sides.forEach((kinds) => {
    const indexes = lines.flatMap((line, index) => (kinds.includes(line.kind) ? [index] : []));
    if (indexes.length === 0) {
      return;
    }

    const segments = tokenize(indexes.map((index) => lines[index].text).join("\n"));
    indexes.forEach((lineIndex, position) => {
      result[lineIndex] = segments[position] ?? result[lineIndex];
    });
  });
  return result;
}
