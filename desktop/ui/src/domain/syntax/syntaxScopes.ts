import type { SyntaxTone } from "./SyntaxTone";

const selectors: [string, SyntaxTone][] = [
  ["comment", "comment"],
  ["punctuation.definition.comment", "comment"],
  ["string", "string"],
  ["punctuation.definition.string", "string"],
  ["punctuation.support.type.property-name", "function"],
  ["markup.inline.raw", "string"],
  ["markup.fenced_code", "string"],
  ["constant.numeric", "number"],
  ["constant.language", "number"],
  ["constant.other.color", "number"],
  ["constant.character", "keyword"],
  ["keyword", "keyword"],
  ["storage", "keyword"],
  ["variable.language", "keyword"],
  ["keyword.operator", "punctuation"],
  ["keyword.operator.new", "keyword"],
  ["keyword.operator.expression", "keyword"],
  ["keyword.operator.logical.python", "keyword"],
  ["punctuation", "punctuation"],
  ["meta.brace", "punctuation"],
  ["punctuation.definition.template-expression", "keyword"],
  ["punctuation.section.embedded", "keyword"],
  ["entity.name.function", "function"],
  ["support.function", "function"],
  ["meta.decorator", "function"],
  ["support.type.property-name", "function"],
  ["markup.underline.link", "function"],
  ["entity.name.type", "type"],
  ["entity.name.class", "type"],
  ["entity.name.namespace", "type"],
  ["entity.other.inherited-class", "type"],
  ["support.type", "type"],
  ["support.class", "type"],
  ["entity.other.attribute-name", "type"],
  ["entity.name.tag", "keyword"],
  ["markup.heading", "heading"],
  ["punctuation.definition.heading", "heading"],
  ["entity.name.section", "heading"]
];

function matches(scope: string, selector: string): boolean {
  return scope === selector || scope.startsWith(`${selector}.`);
}

export function toneOfScopes(scopes: readonly string[]): SyntaxTone | null {
  for (let index = scopes.length - 1; index >= 0; index--) {
    let best: [string, SyntaxTone] | null = null;
    for (const entry of selectors) {
      if (matches(scopes[index], entry[0]) && (!best || entry[0].length > best[0].length)) {
        best = entry;
      }
    }

    if (best) {
      return best[1];
    }
  }

  return null;
}
