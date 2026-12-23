import type { TaskChecklist } from "../../api/types/tasks";

const itemPattern = /^[ \t]*[-*+] \[[ xX]\][ \t]+\S/;
const checkedPattern = /^[ \t]*[-*+] \[[xX]\]/;
const fencePattern = /^ {0,3}(`{3,}|~{3,})(.*)$/;

interface Fence {
  marker: string;
  length: number;
}

function itemLineNumbers(lines: string[]): number[] {
  const found: number[] = [];
  let open: Fence | null = null;
  lines.forEach((line, at) => {
    const fence = fencePattern.exec(line);
    if (fence) {
      const marker = fence[1][0];
      const length = fence[1].length;
      if (open === null) {
        open = { marker, length };
      } else if (marker === open.marker && length >= open.length && fence[2].trim() === "") {
        open = null;
      }
      return;
    }

    if (open === null && itemPattern.test(line)) {
      found.push(at);
    }
  });
  return found;
}

export function countChecklist(text: string): TaskChecklist {
  const lines = text.split("\n");
  const items = itemLineNumbers(lines).map((at) => lines[at]);
  return { done: items.filter((line) => checkedPattern.test(line)).length, total: items.length };
}

export function setChecklistItem(text: string, index: number, checked: boolean): string {
  const lines = text.split("\n");
  const position = itemLineNumbers(lines)[index];
  if (position === undefined) {
    return text;
  }

  lines[position] = lines[position].replace(/\[[ xX]\]/, checked ? "[x]" : "[ ]");
  return lines.join("\n");
}

export function checklistIndexAtLine(text: string, lineNumber: number): number {
  return itemLineNumbers(text.split("\n")).indexOf(lineNumber - 1);
}

export function isChecklistItemChecked(text: string, index: number): boolean {
  const lines = text.split("\n");
  const position = itemLineNumbers(lines)[index];
  return position !== undefined && checkedPattern.test(lines[position]);
}
