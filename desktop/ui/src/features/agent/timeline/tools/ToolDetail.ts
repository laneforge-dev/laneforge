import type { FileEdit } from "./FileEdit";
import type { TodoItem } from "./TodoItem";

export type ToolDetail =
  | { kind: "edit"; files: FileEdit[] }
  | {
      kind: "command";
      command: string;
      cwd: string | null;
      description: string | null;
      exitCode: number | null;
      durationMs: number | null;
      output: string | null;
    }
  | { kind: "read"; path: string; range: string | null; output: string | null }
  | {
      kind: "search";
      query: string;
      scope: string | null;
      matches: number | null;
      unit: string;
      truncated: boolean;
      output: string | null;
    }
  | { kind: "web"; operation: "search" | "fetch" | "open" | "find"; target: string; detail: string | null; output: string | null }
  | { kind: "mcp"; server: string | null; tool: string; fields: [string, string][]; output: string | null }
  | { kind: "task"; agent: string | null; description: string | null; prompt: string | null; output: string | null }
  | { kind: "todo"; items: TodoItem[] }
  | { kind: "generic"; fields: [string, string][] | null; text: string | null; output: string | null };
