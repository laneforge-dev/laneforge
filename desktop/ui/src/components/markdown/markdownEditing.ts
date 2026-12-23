export interface TextSelection {
  start: number;
  end: number;
}

interface EditResult {
  text: string;
  selection: TextSelection;
}

export type MarkdownAction = "heading" | "bold" | "italic" | "code" | "link" | "list" | "ordered" | "task" | "quote";

type ListKind = "list" | "ordered" | "task" | "quote";

function lineBounds(text: string, selection: TextSelection) {
  const start = text.lastIndexOf("\n", selection.start - 1) + 1;
  const endIndex = text.indexOf("\n", selection.end);
  return { start, end: endIndex === -1 ? text.length : endIndex };
}

function wrap(text: string, selection: TextSelection, before: string, after = before, placeholder = "text"): EditResult {
  const selected = text.slice(selection.start, selection.end);
  const outside = text.slice(selection.start - before.length, selection.start) === before && text.slice(selection.end, selection.end + after.length) === after;
  if (selected && outside) {
    const start = selection.start - before.length;
    return { text: text.slice(0, start) + selected + text.slice(selection.end + after.length), selection: { start, end: start + selected.length } };
  }

  const content = selected || placeholder;
  const start = selection.start + before.length;
  return { text: text.slice(0, selection.start) + before + content + after + text.slice(selection.end), selection: { start, end: start + content.length } };
}

function toggleHeading(text: string, selection: TextSelection): EditResult {
  const bounds = lineBounds(text, selection);
  const lines = text.slice(bounds.start, bounds.end).split("\n");
  const allHeadings = lines.every((line) => line.startsWith("## "));
  const changed = lines.map((line) => (allHeadings ? line.slice(3) : `## ${line}`)).join("\n");
  return { text: text.slice(0, bounds.start) + changed + text.slice(bounds.end), selection: { start: bounds.start, end: bounds.start + changed.length } };
}

function listKindOf(marker: string): ListKind | null {
  if (!marker) {
    return null;
  }

  if (marker.startsWith("- [")) {
    return "task";
  }

  if (/^\d/.test(marker)) {
    return "ordered";
  }

  return marker.startsWith(">") ? "quote" : "list";
}

function markerFor(kind: ListKind, index: number): string {
  switch (kind) {
    case "ordered":
      return `${index + 1}. `;
    case "task":
      return "- [ ] ";
    case "quote":
      return "> ";
    case "list":
      return "- ";
  }
}

function setListMarker(text: string, selection: TextSelection, kind: ListKind): EditResult {
  const bounds = lineBounds(text, selection);
  const lines = text.slice(bounds.start, bounds.end).split("\n");
  const parsed = lines.map((line) => {
    const match = /^(\s*)(- \[[ xX]\] |\d+\. |- |\* |> )?(.*)$/.exec(line);
    return { indent: match?.[1] ?? "", kind: listKindOf(match?.[2] ?? ""), rest: match?.[3] ?? line };
  });
  const remove = parsed.every((line) => line.kind === kind);
  const changed = parsed.map((line, index) => line.indent + (remove ? "" : markerFor(kind, index)) + line.rest).join("\n");
  const end = bounds.start + changed.length;
  const caretOnly = selection.start === selection.end && lines.length === 1;
  return { text: text.slice(0, bounds.start) + changed + text.slice(bounds.end), selection: caretOnly ? { start: end, end } : { start: bounds.start, end } };
}

export function applyMarkdownAction(action: MarkdownAction, text: string, selection: TextSelection): EditResult {
  switch (action) {
    case "heading":
      return toggleHeading(text, selection);
    case "bold":
      return wrap(text, selection, "**");
    case "italic":
      return wrap(text, selection, "_");
    case "code":
      return text.slice(selection.start, selection.end).includes("\n") ? wrap(text, selection, "```\n", "\n```", "code") : wrap(text, selection, "`", "`", "code");
    case "link": {
      const label = text.slice(selection.start, selection.end) || "link";
      const start = selection.start + label.length + 3;
      return { text: `${text.slice(0, selection.start)}[${label}](https://)${text.slice(selection.end)}`, selection: { start, end: start + 8 } };
    }
    case "list":
    case "ordered":
    case "task":
    case "quote":
      return setListMarker(text, selection, action);
  }
}

export function indentLines(text: string, selection: TextSelection, outdent: boolean): EditResult {
  const bounds = lineBounds(text, selection);
  const lines = text.slice(bounds.start, bounds.end).split("\n");
  const changed = lines.map((line) => (outdent ? line.replace(/^ {1,2}/, "") : `  ${line}`));
  const firstShift = changed[0].length - lines[0].length;
  const total = changed.join("\n").length - lines.join("\n").length;
  return {
    text: text.slice(0, bounds.start) + changed.join("\n") + text.slice(bounds.end),
    selection: { start: Math.max(bounds.start, selection.start + firstShift), end: selection.end + total }
  };
}

export function isListLine(text: string, caret: number): boolean {
  const start = text.lastIndexOf("\n", caret - 1) + 1;
  return /^\s*(- \[[ xX]\] |- |\* |\d+\. |> )/.test(text.slice(start));
}

export function continueList(text: string, caret: number): EditResult | null {
  const start = text.lastIndexOf("\n", caret - 1) + 1;
  const match = /^(\s*)(- \[[ xX]\] |- |\* |(\d+)\. |> )(.*)$/.exec(text.slice(start, caret));
  if (!match) {
    return null;
  }

  const [, indent, marker, number, content] = match;
  if (!content.trim()) {
    return { text: text.slice(0, start) + text.slice(caret), selection: { start, end: start } };
  }

  const nextMarker = number ? `${Number(number) + 1}. ` : marker.startsWith("- [") ? "- [ ] " : marker;
  const insert = `\n${indent}${nextMarker}`;
  const next = caret + insert.length;
  return { text: text.slice(0, caret) + insert + text.slice(caret), selection: { start: next, end: next } };
}

export function insertAt(text: string, caret: number, snippet: string): EditResult {
  const before = text.slice(0, caret);
  const lead = before === "" || before.endsWith("\n") ? "" : "\n";
  const inserted = `${lead}${snippet}\n`;
  const next = caret + inserted.length;
  return { text: before + inserted + text.slice(caret), selection: { start: next, end: next } };
}

export function wordCount(text: string): number {
  const trimmed = text.trim();
  return trimmed ? trimmed.split(/\s+/).length : 0;
}

const fencePattern = /^\s*(```|~~~)/;
const keptSpace = "\u00a0";

export function withKeptBlankLines(text: string): string {
  const lines = text.replace(/\r\n?/g, "\n").split("\n");
  const result: string[] = [];
  let fenced = false;
  let blanks = 0;
  const flush = () => {
    if (blanks > 0) {
      result.push(...(result.length > 0 ? [""] : []), ...Array.from({ length: blanks }, () => keptSpace), "");
    }
    blanks = 0;
  };
  for (const line of lines) {
    if (fencePattern.test(line)) {
      flush();
      fenced = !fenced;
      result.push(line);
    } else if (!fenced && line.trim() === "") {
      blanks += 1;
    } else {
      flush();
      result.push(line);
    }
  }
  flush();
  return result.join("\n");
}
