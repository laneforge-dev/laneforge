import type { SyntaxTokenizer } from "./SyntaxTokenizer";

export async function loadSyntaxTokenizer(path: string): Promise<SyntaxTokenizer | null> {
  const { configureMonaco, languageFor } = await import("@/features/diff/monacoSetup");
  const monaco = configureMonaco();
  const language = languageFor(path);
  if (language === "plaintext") {
    return null;
  }

  await monaco.editor.colorize("", language, {});
  return (text) => monaco.editor.tokenize(text, language);
}
