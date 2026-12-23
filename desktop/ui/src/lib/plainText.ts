const fence = /^\s{0,3}(`{3,}|~{3,})/;
const thematicBreak = /^\s{0,3}([-*_])(\s*\1){2,}\s*$/;
const tableDivider = /^\s*\|?\s*:?-+:?\s*(\|\s*:?-+:?\s*)*\|?\s*$/;
const escaped = /\\([\\`*_{}[\]()#+\-.!|~>])/g;
const escapeBase = 0xe000;
const escapedMarker = /[\ue000-\ue07f]/g;
const blockPrefix = /^\s{0,3}(>\s?)*\s*(#{1,6}\s+|([-*+]|\d{1,9}[.)])\s+(\[[ xX]\]\s+)?)?/;
const closingHashes = /\s+#+\s*$/;
const codeSpan = /(`+)(.+?)\1/;

const inlineRules: [RegExp, string][] = [
  [/!\[([^\]]*)\]\([^)]*\)/g, "$1"],
  [/\[([^\]]+)\]\([^)]*\)/g, "$1"],
  [/\[([^\]]+)\]\[[^\]]*\]/g, "$1"],
  [/<((?:https?|mailto):[^>\s]+)>/g, "$1"],
  [/<\/?[a-zA-Z][^>]*>/g, ""],
  [/(\*\*|__)(?=\S)(.+?)(?<=\S)\1/g, "$2"],
  [/~~(?=\S)(.+?)(?<=\S)~~/g, "$1"],
  [/(^|[^\w*])\*(?=\S)([^*]+?)(?<=\S)\*(?![\w*])/g, "$1$2"],
  [/(^|[^\w])_(?=\S)([^_]+?)(?<=\S)_(?!\w)/g, "$1$2"]
];

function plainInline(text: string): string {
  const shielded = text.replace(escaped, (_, character: string) => String.fromCharCode(escapeBase + character.charCodeAt(0)));
  return inlineRules
    .reduce((current, [pattern, replacement]) => current.replace(pattern, replacement), shielded)
    .replace(escapedMarker, (marker) => String.fromCharCode(marker.charCodeAt(0) - escapeBase));
}

function withoutTablePipes(text: string): string {
  if (!/^\s*\|.*\|\s*$/.test(text)) {
    return text;
  }
  return text.trim().slice(1, -1).split("|").map((cell) => cell.trim()).join("  ");
}

function plainLine(line: string): string {
  const parts = withoutTablePipes(line.replace(blockPrefix, "").replace(closingHashes, "")).split(codeSpan);
  return parts
    .map((part, index) => (index % 3 === 0 ? plainInline(part) : index % 3 === 2 ? part : ""))
    .join("")
    .trimEnd();
}

export function markdownToPlainText(markdown: string): string {
  const lines: string[] = [];
  let inFence = false;
  for (const line of markdown.replace(/\r\n?/g, "\n").split("\n")) {
    if (fence.test(line)) {
      inFence = !inFence;
      continue;
    }
    if (inFence) {
      lines.push(line.trimEnd());
    } else if (!thematicBreak.test(line) && !tableDivider.test(line)) {
      lines.push(plainLine(line));
    }
  }
  return lines.join("\n").replace(/\n{3,}/g, "\n\n").trim();
}

export function plainPreview(markdown: string): string {
  return markdownToPlainText(markdown).replace(/\s+/g, " ").trim();
}
