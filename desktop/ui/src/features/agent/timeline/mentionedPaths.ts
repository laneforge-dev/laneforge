import type { AgentMediaReference } from "../../../api/types/media";
import type { MarkdownNode } from "./MarkdownNode";

const linePattern = /^(.*?)(?::(\d+)(?::\d+)?)?$/;

function normalize(path: string): string {
  return path.replaceAll("\\", "/").replace(/^file:\/\//, "").replace(/^\.\//, "");
}

function mentioned(media: AgentMediaReference[]): AgentMediaReference[] {
  return media.filter((entry) => entry.sources.includes("Mentioned") && entry.path);
}

function samePath(reference: string, candidate: string): boolean {
  const windows = /^[a-z]:\//i.test(reference);
  const left = windows ? reference.toLowerCase() : reference;
  const right = windows ? candidate.toLowerCase() : candidate;
  return left === right || left.endsWith(`/${right}`);
}

export function findMention(text: string, media: AgentMediaReference[]): AgentMediaReference | null {
  const match = linePattern.exec(text.trim());
  const candidate = normalize(match?.[1] ?? "");
  if (candidate.length < 3 || !/[./]/.test(candidate)) {
    return null;
  }

  const line = match?.[2] ? Number(match[2]) : null;
  const matches = mentioned(media).filter((entry) => samePath(normalize(entry.path ?? ""), candidate));
  return matches.find((entry) => entry.line === line) ?? matches[0] ?? null;
}

interface Needle {
  text: string;
  id: string;
}

function needles(media: AgentMediaReference[]): Needle[] {
  return mentioned(media)
    .flatMap((entry) => {
      const path = entry.path ?? "";
      return entry.line === null ? [{ text: path, id: entry.id }] : [{ text: `${path}:${entry.line}`, id: entry.id }, { text: path, id: entry.id }];
    })
    .sort((left, right) => right.text.length - left.text.length);
}

function split(value: string, all: Needle[]): MarkdownNode[] {
  const nodes: MarkdownNode[] = [];
  let rest = value;
  for (;;) {
    let best: { index: number; needle: Needle } | null = null;
    for (const needle of all) {
      const index = rest.indexOf(needle.text);
      if (index >= 0 && (!best || index < best.index)) {
        best = { index, needle };
      }
    }

    if (!best) {
      break;
    }

    if (best.index > 0) {
      nodes.push({ type: "text", value: rest.slice(0, best.index) });
    }
    nodes.push({ type: "inlineCode", value: best.needle.text, data: { hProperties: { dataMediaId: best.needle.id } } });
    rest = rest.slice(best.index + best.needle.text.length);
  }

  if (rest) {
    nodes.push({ type: "text", value: rest });
  }

  return nodes;
}

function visit(node: MarkdownNode, all: Needle[]): void {
  if (!node.children || node.type === "link" || node.type === "code" || node.type === "inlineCode") {
    return;
  }

  node.children = node.children.flatMap((child) => {
    if (child.type === "text" && child.value) {
      return split(child.value, all);
    }

    visit(child, all);
    return [child];
  });
}

export function remarkMentionedPaths(media: AgentMediaReference[]) {
  const all = needles(media);
  return () => (tree: MarkdownNode) => {
    if (all.length > 0) {
      visit(tree, all);
    }
  };
}
