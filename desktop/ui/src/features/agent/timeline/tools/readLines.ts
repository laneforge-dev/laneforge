import { splitLines } from "../../../../domain/timeline/tools/diffLines";
import type { ReadLine } from "./ReadLine";

const numberedLine = /^\s*(\d+)(?:→|\t)(.*)$/;

export function parseReadOutput(text: string): ReadLine[] {
  const lines = splitLines(text);
  if (!numberedLine.test(lines[0] ?? "")) {
    return lines.map((line) => ({ number: null, text: line, code: true }));
  }

  return lines.map((line) => {
    const match = numberedLine.exec(line);
    return match ? { number: Number(match[1]), text: match[2], code: true } : { number: null, text: line, code: false };
  });
}
