import { createHighlighterCore, type HighlighterCore } from "shiki/core";
import { createJavaScriptRegexEngine } from "shiki/engine/javascript";
import { bundledLanguages } from "shiki/langs";
import { INITIAL, type IGrammar, type StateStack } from "shiki/textmate";
import type { SyntaxSegment } from "./SyntaxSegment";
import { syntaxLanguageFor } from "./syntaxLanguage";
import { toneOfScopes } from "./syntaxScopes";

export const MAX_TOKENIZED_LINE = 20000;
const LINE_TIME_LIMIT_MS = 500;

let highlighter: Promise<HighlighterCore> | null = null;

function loadHighlighter(): Promise<HighlighterCore> {
  highlighter ??= createHighlighterCore({ engine: createJavaScriptRegexEngine({ forgiving: true }), langs: [], themes: [] });
  return highlighter;
}

export async function loadSyntaxGrammar(language: string): Promise<IGrammar | null> {
  const loader = bundledLanguages[language as keyof typeof bundledLanguages];
  if (!loader) {
    return null;
  }

  const instance = await loadHighlighter();
  if (!instance.getLoadedLanguages().includes(language)) {
    await instance.loadLanguage(loader);
  }

  return instance.getLanguage(language) as unknown as IGrammar;
}

export function tokenizeLine(grammar: IGrammar, line: string, state: StateStack): { segments: SyntaxSegment[]; state: StateStack } {
  if (line.length > MAX_TOKENIZED_LINE) {
    return { segments: [{ text: line, tone: null }], state };
  }

  const result = grammar.tokenizeLine(line, state, LINE_TIME_LIMIT_MS);
  const segments: SyntaxSegment[] = [];
  for (const token of result.tokens) {
    const text = line.slice(token.startIndex, token.endIndex);
    if (text.length === 0) {
      continue;
    }

    const tone = toneOfScopes(token.scopes);
    const previous = segments.at(-1);
    if (previous && previous.tone === tone) {
      previous.text += text;
    } else {
      segments.push({ text, tone });
    }
  }

  return { segments, state: result.ruleStack };
}

export function tokenizeText(grammar: IGrammar, text: string): SyntaxSegment[][] {
  let state: StateStack = INITIAL;
  return text.split("\n").map((line) => {
    const result = tokenizeLine(grammar, line, state);
    state = result.state;
    return result.segments;
  });
}

export async function loadGrammarForPath(path: string): Promise<{ language: string; grammar: IGrammar } | null> {
  const language = syntaxLanguageFor(path);
  const grammar = language ? await loadSyntaxGrammar(language) : null;
  return language && grammar ? { language, grammar } : null;
}
