import { segmentLine } from "./highlightDiff";
import type { ReadLine } from "./ReadLine";
import type { SyntaxSegment } from "./SyntaxSegment";
import type { SyntaxTokenizer } from "./SyntaxTokenizer";

export function highlightCode(lines: ReadLine[], tokenize: SyntaxTokenizer): SyntaxSegment[][] {
  const result: SyntaxSegment[][] = lines.map((line) => [{ text: line.text, tone: null }]);
  const indexes = lines.flatMap((line, index) => (line.code ? [index] : []));
  if (indexes.length === 0) {
    return result;
  }

  const tokens = tokenize(indexes.map((index) => lines[index].text).join("\n"));
  indexes.forEach((lineIndex, position) => {
    result[lineIndex] = segmentLine(lines[lineIndex].text, tokens[position] ?? []);
  });
  return result;
}
