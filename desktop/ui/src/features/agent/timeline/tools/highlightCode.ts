import type { SyntaxSegment } from "@/features/syntax/SyntaxSegment";
import type { SyntaxTokenizer } from "@/features/syntax/SyntaxTokenizer";
import type { ReadLine } from "./ReadLine";

export function highlightCode(lines: ReadLine[], tokenize: SyntaxTokenizer): SyntaxSegment[][] {
  const result: SyntaxSegment[][] = lines.map((line) => [{ text: line.text, tone: null }]);
  const indexes = lines.flatMap((line, index) => (line.code ? [index] : []));
  if (indexes.length === 0) {
    return result;
  }

  const segments = tokenize(indexes.map((index) => lines[index].text).join("\n"));
  indexes.forEach((lineIndex, position) => {
    result[lineIndex] = segments[position] ?? result[lineIndex];
  });
  return result;
}
