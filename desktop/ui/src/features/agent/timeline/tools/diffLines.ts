import { structuredPatch } from "diff";
import type { DiffLine } from "./DiffLine";
import type { FileEdit } from "./FileEdit";
import { asObject, num } from "./jsonValues";

const hunkHeader = /^@@ -(\d+)(?:,\d+)? \+(\d+)(?:,\d+)? @@(.*)$/;

export function splitLines(text: string): string[] {
  const lines = text.replace(/\r\n?/g, "\n").split("\n");
  if (lines.length > 1 && lines.at(-1) === "") {
    lines.pop();
  }

  return lines;
}

export function fileEdit(path: string, change: FileEdit["change"], lines: DiffLine[], movePath: string | null = null): FileEdit {
  return {
    path,
    change,
    movePath,
    lines,
    added: lines.filter((line) => line.kind === "add").length,
    removed: lines.filter((line) => line.kind === "remove").length
  };
}

export function allLines(text: string, kind: "add" | "remove"): DiffLine[] {
  if (text.length === 0) {
    return [];
  }

  return splitLines(text).map((line, index) => ({
    kind,
    text: line,
    oldNumber: kind === "remove" ? index + 1 : null,
    newNumber: kind === "add" ? index + 1 : null
  }));
}

export function parseUnifiedDiff(diff: string): DiffLine[] {
  const lines: DiffLine[] = [];
  let oldNumber = 0;
  let newNumber = 0;
  let inHunk = false;
  for (const raw of splitLines(diff)) {
    const header = hunkHeader.exec(raw);
    if (header) {
      if (inHunk) {
        lines.push({ kind: "gap", text: header[3].trim(), oldNumber: null, newNumber: null });
      }

      oldNumber = Number(header[1]);
      newNumber = Number(header[2]);
      inHunk = true;
      continue;
    }

    if (!inHunk || raw.startsWith("\\")) {
      continue;
    }

    const marker = raw[0];
    const text = raw.slice(1);
    if (marker === "+") {
      lines.push({ kind: "add", text, oldNumber: null, newNumber: newNumber++ });
    } else if (marker === "-") {
      lines.push({ kind: "remove", text, oldNumber: oldNumber++, newNumber: null });
    } else {
      lines.push({ kind: "context", text: marker === " " ? text : raw, oldNumber: oldNumber++, newNumber: newNumber++ });
    }
  }

  return lines;
}

export function fromHunks(hunks: unknown, numbered = true): DiffLine[] | null {
  if (!Array.isArray(hunks)) {
    return null;
  }

  const lines: DiffLine[] = [];
  for (const [index, value] of hunks.entries()) {
    const hunk = asObject(value);
    const hunkLines = hunk?.lines;
    if (!hunk || !Array.isArray(hunkLines)) {
      return null;
    }

    if (index > 0) {
      lines.push({ kind: "gap", text: "", oldNumber: null, newNumber: null });
    }

    let oldNumber = num(hunk, "oldStart") ?? 1;
    let newNumber = num(hunk, "newStart") ?? 1;
    for (const entry of hunkLines) {
      if (typeof entry !== "string" || entry.startsWith("\\")) {
        continue;
      }

      const text = entry.slice(1).replace(/\r$/, "");
      if (entry.startsWith("+")) {
        lines.push({ kind: "add", text, oldNumber: null, newNumber: numbered ? newNumber : null });
        newNumber++;
      } else if (entry.startsWith("-")) {
        lines.push({ kind: "remove", text, oldNumber: numbered ? oldNumber : null, newNumber: null });
        oldNumber++;
      } else {
        lines.push({ kind: "context", text, oldNumber: numbered ? oldNumber : null, newNumber: numbered ? newNumber : null });
        oldNumber++;
        newNumber++;
      }
    }
  }

  return lines;
}

export function diffStrings(oldText: string, newText: string): DiffLine[] {
  const patch = structuredPatch("a", "b", normalize(oldText), normalize(newText), undefined, undefined, { context: 3 });
  return fromHunks(patch.hunks, false) ?? [];
}

export function parseApplyPatch(patch: string): FileEdit[] {
  const files: FileEdit[] = [];
  let current: { path: string; change: FileEdit["change"]; movePath: string | null; lines: DiffLine[] } | null = null;
  const flush = () => {
    if (current) {
      files.push(fileEdit(current.path, current.change, current.lines, current.movePath));
    }
  };

  for (const raw of splitLines(patch)) {
    const operation = /^\*\*\* (Add|Update|Delete) File: (.+)$/.exec(raw);
    if (operation) {
      flush();
      const change = operation[1] === "Add" ? "add" : operation[1] === "Delete" ? "delete" : "update";
      current = { path: operation[2].trim(), change, movePath: null, lines: [] };
      continue;
    }

    const move = /^\*\*\* Move to: (.+)$/.exec(raw);
    if (move && current) {
      current.change = "move";
      current.movePath = move[1].trim();
      continue;
    }

    if (!current || raw.startsWith("***")) {
      continue;
    }

    if (raw.startsWith("@@")) {
      if (current.lines.length > 0) {
        current.lines.push({ kind: "gap", text: raw.slice(2).trim(), oldNumber: null, newNumber: null });
      }
    } else if (raw.startsWith("+")) {
      current.lines.push({ kind: "add", text: raw.slice(1), oldNumber: null, newNumber: null });
    } else if (raw.startsWith("-")) {
      current.lines.push({ kind: "remove", text: raw.slice(1), oldNumber: null, newNumber: null });
    } else {
      current.lines.push({ kind: "context", text: raw.startsWith(" ") ? raw.slice(1) : raw, oldNumber: null, newNumber: null });
    }
  }

  flush();
  return files;
}

function normalize(text: string): string {
  const unified = text.replace(/\r\n?/g, "\n");
  return unified.length === 0 || unified.endsWith("\n") ? unified : `${unified}\n`;
}
