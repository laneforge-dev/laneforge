import type * as Monaco from "monaco-editor/editor/editor.api";
import { INITIAL, type IGrammar } from "shiki/textmate";
import { loadGrammarForPath, tokenizeLine } from "@/features/syntax/syntaxHighlighter";
import { GrammarState } from "./GrammarState";

const registered = new Set<string>();

function register(monaco: typeof Monaco, language: string, grammar: IGrammar): void {
  if (registered.has(language)) {
    return;
  }

  registered.add(language);
  monaco.languages.register({ id: language });
  monaco.languages.setTokensProvider(language, {
    getInitialState: () => new GrammarState(INITIAL),
    tokenize(line, state) {
      const result = tokenizeLine(grammar, line, (state as GrammarState).stack);
      let offset = 0;
      const tokens = result.segments.map((segment) => {
        const token = { startIndex: offset, scopes: segment.tone ?? "" };
        offset += segment.text.length;
        return token;
      });
      return { tokens: tokens.length > 0 ? tokens : [{ startIndex: 0, scopes: "" }], endState: new GrammarState(result.state) };
    }
  });
}

export async function applySyntaxLanguage(monaco: typeof Monaco, models: Monaco.editor.ITextModel[], path: string): Promise<void> {
  const loaded = await loadGrammarForPath(path);
  if (!loaded) {
    return;
  }

  register(monaco, loaded.language, loaded.grammar);
  for (const model of models) {
    if (!model.isDisposed()) {
      monaco.editor.setModelLanguage(model, loaded.language);
    }
  }
}
