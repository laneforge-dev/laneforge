import type { DiffLine } from "./DiffLine";
import type { SyntaxSegment } from "./SyntaxSegment";
import type { SyntaxTokenizer } from "./SyntaxTokenizer";
import type { SyntaxToken } from "./SyntaxToken";
import type { SyntaxTone } from "./SyntaxTone";

const tones: readonly SyntaxTone[] = ["keyword", "type", "string", "number", "comment"];

export function syntaxTone(type: string): SyntaxTone | null {
  const head = type.split(".")[0];
  return tones.find((tone) => tone === head) ?? null;
}

export function segmentLine(text: string, tokens: SyntaxToken[]): SyntaxSegment[] {
  const segments: SyntaxSegment[] = [];
  tokens.forEach((token, index) => {
    const end = index + 1 < tokens.length ? tokens[index + 1].offset : text.length;
    const piece = text.slice(token.offset, end);
    if (piece.length === 0) {
      return;
    }

    const tone = syntaxTone(token.type);
    const previous = segments.at(-1);
    if (previous && previous.tone === tone) {
      previous.text += piece;
    } else {
      segments.push({ text: piece, tone });
    }
  });
  return segments.length > 0 || text.length === 0 ? segments : [{ text, tone: null }];
}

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

    const tokens = tokenize(indexes.map((index) => lines[index].text).join("\n"));
    indexes.forEach((lineIndex, position) => {
      result[lineIndex] = segmentLine(lines[lineIndex].text, tokens[position] ?? []);
    });
  });
  return result;
}
