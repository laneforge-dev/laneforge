import type { DiffLine } from "./DiffLine";

export interface FileEdit {
  path: string;
  change: "add" | "update" | "delete" | "move";
  movePath: string | null;
  lines: DiffLine[];
  added: number;
  removed: number;
}
