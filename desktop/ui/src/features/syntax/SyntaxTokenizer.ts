import type { SyntaxSegment } from "./SyntaxSegment";

export type SyntaxTokenizer = (text: string) => SyntaxSegment[][];
