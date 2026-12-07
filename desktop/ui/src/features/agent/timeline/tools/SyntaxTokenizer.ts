import type { SyntaxToken } from "./SyntaxToken";

export type SyntaxTokenizer = (text: string) => SyntaxToken[][];
