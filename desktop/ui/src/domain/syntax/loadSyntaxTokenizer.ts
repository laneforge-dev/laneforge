import type { SyntaxTokenizer } from "./SyntaxTokenizer";

export async function loadSyntaxTokenizer(path: string): Promise<SyntaxTokenizer | null> {
  const { loadGrammarForPath, tokenizeText } = await import("./syntaxHighlighter");
  const loaded = await loadGrammarForPath(path);
  return loaded ? (text) => tokenizeText(loaded.grammar, text) : null;
}
