import type { SyntaxTone } from "./SyntaxTone";

export interface SyntaxSegment {
  text: string;
  tone: SyntaxTone | null;
}
