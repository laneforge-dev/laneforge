import type { DiffLine } from "./DiffLine";
import { allLines, diffStrings, fileEdit, fromHunks } from "./diffLines";
import { asObject, num, parseObject, str, type JsonObject } from "./jsonValues";
import type { NormalizedTool } from "./NormalizedTool";
import type { TodoItem } from "./TodoItem";
import type { ToolDetail } from "./ToolDetail";
import type { ToolPayload } from "./ToolPayload";

export function normalizeClaude(payload: ToolPayload): NormalizedTool | null {
  const input = parseObject(payload.input);
  if (!input) {
    return null;
  }

  const data = parseObject(payload.resultData);
  const detail = claudeDetail(payload.name, input, data, payload.result, payload.isError);
  return detail ? { name: payload.name, label: payload.name, target: null, isError: payload.isError, detail } : null;
}

function claudeDetail(name: string, input: JsonObject, data: JsonObject | null, result: string | null, isError: boolean): ToolDetail | null {
  switch (name) {
    case "Edit":
    case "MultiEdit":
      return edit(input, data);
    case "Write":
      return write(input, data);
    case "NotebookEdit": {
      const path = str(input, "notebook_path");
      return path ? { kind: "edit", files: [fileEdit(path, "update", allLines(str(input, "new_source") ?? "", "add"))] } : null;
    }
    case "Bash":
      return bash(input, data, result, isError);
    case "Read":
      return read(input, data, result);
    case "Grep":
      return grep(input, data, result);
    case "Glob":
      return glob(input, data, result);
    case "WebFetch": {
      const url = str(input, "url");
      const code = num(data, "code");
      return url
        ? { kind: "web", operation: "fetch", target: url, detail: code === null ? str(input, "prompt") : `HTTP ${code}`, output: result }
        : null;
    }
    case "WebSearch": {
      const query = str(input, "query");
      return query ? { kind: "web", operation: "search", target: query, detail: null, output: result } : null;
    }
    case "Task":
    case "Agent":
      return {
        kind: "task",
        agent: str(input, "subagent_type"),
        description: str(input, "description"),
        prompt: str(input, "prompt"),
        output: result
      };
    case "TodoWrite":
      return todos(input);
    case "AskUserQuestion":
      return questions(input, result);
    default:
      return null;
  }
}

function edit(input: JsonObject, data: JsonObject | null): ToolDetail | null {
  const path = str(input, "file_path");
  if (!path) {
    return null;
  }

  const patched = fromHunks(data?.structuredPatch);
  if (patched && patched.length > 0) {
    return { kind: "edit", files: [fileEdit(path, "update", patched)] };
  }

  const edits = Array.isArray(input.edits) ? input.edits.map(asObject) : [input];
  const lines: DiffLine[] = [];
  for (const entry of edits) {
    const oldText = str(entry, "old_string") ?? "";
    const newText = typeof entry?.new_string === "string" ? entry.new_string : null;
    if (newText === null) {
      return null;
    }

    if (lines.length > 0) {
      lines.push({ kind: "gap", text: "", oldNumber: null, newNumber: null });
    }

    lines.push(...diffStrings(oldText, newText));
  }

  return { kind: "edit", files: [fileEdit(path, "update", lines)] };
}

function write(input: JsonObject, data: JsonObject | null): ToolDetail | null {
  const path = str(input, "file_path");
  const content = typeof input.content === "string" ? input.content : null;
  if (!path || content === null) {
    return null;
  }

  const patched = data?.type === "update" ? fromHunks(data.structuredPatch) : null;
  return patched && patched.length > 0
    ? { kind: "edit", files: [fileEdit(path, "update", patched)] }
    : { kind: "edit", files: [fileEdit(path, "add", allLines(content, "add"))] };
}

function bash(input: JsonObject, data: JsonObject | null, result: string | null, isError: boolean): ToolDetail | null {
  const command = str(input, "command");
  if (!command) {
    return null;
  }

  const failure = isError && result ? /^Exit code (-?\d+)\r?\n?/.exec(result) : null;
  return {
    kind: "command",
    command,
    cwd: null,
    description: str(input, "description"),
    exitCode: failure ? Number(failure[1]) : result === null || isError || data?.interrupted === true ? null : 0,
    durationMs: null,
    output: failure && result ? result.slice(failure[0].length) : result
  };
}

function read(input: JsonObject, data: JsonObject | null, result: string | null): ToolDetail | null {
  const path = str(input, "file_path");
  if (!path) {
    return null;
  }

  const file = asObject(data?.file);
  const start = num(file, "startLine") ?? num(input, "offset");
  const count = num(file, "numLines") ?? num(input, "limit");
  const total = num(file, "totalLines");
  let range: string | null = null;
  if (start !== null && count !== null) {
    range = `lines ${start}–${start + Math.max(count, 1) - 1}${total !== null ? ` of ${total}` : ""}`;
  } else if (total !== null) {
    range = `${total} lines`;
  }

  return { kind: "read", path, range, output: result };
}

function grep(input: JsonObject, data: JsonObject | null, result: string | null): ToolDetail | null {
  const query = str(input, "pattern");
  if (!query) {
    return null;
  }

  const mode = str(data, "mode") ?? str(input, "output_mode") ?? "files_with_matches";
  const matches = mode === "content" ? num(data, "numLines") : num(data, "numFiles");
  return {
    kind: "search",
    query,
    scope: [str(input, "path"), str(input, "glob"), str(input, "type")].filter(Boolean).join(" · ") || null,
    matches: matches ?? countLines(result),
    unit: mode === "content" ? "lines" : mode === "count" ? "counts" : "files",
    truncated: false,
    output: result
  };
}

function glob(input: JsonObject, data: JsonObject | null, result: string | null): ToolDetail | null {
  const query = str(input, "pattern");
  if (!query) {
    return null;
  }

  return {
    kind: "search",
    query,
    scope: str(input, "path"),
    matches: num(data, "numFiles") ?? countLines(result),
    unit: "files",
    truncated: data?.truncated === true,
    output: result
  };
}

function todos(input: JsonObject): ToolDetail | null {
  if (!Array.isArray(input.todos)) {
    return null;
  }

  const items: TodoItem[] = input.todos.map(asObject).flatMap((todo) => {
    const text = str(todo, "content", "activeForm");
    return text ? [{ text, status: todoStatus(str(todo, "status")) }] : [];
  });
  return { kind: "todo", items };
}

function questions(input: JsonObject, result: string | null): ToolDetail | null {
  if (!Array.isArray(input.questions)) {
    return null;
  }

  const fields = input.questions.map(asObject).flatMap((entry): [string, string][] => {
    const text = str(entry, "question");
    return text ? [[str(entry, "header") ?? "question", text]] : [];
  });
  return fields.length > 0 ? { kind: "generic", fields, text: null, output: result } : null;
}

export function todoStatus(status: string | null): TodoItem["status"] {
  return status === "completed" || status === "in_progress" ? status : "pending";
}

function countLines(result: string | null): number | null {
  if (!result || /^No (files|matches) found/i.test(result)) {
    return result ? 0 : null;
  }

  const found = /^Found (\d+) /.exec(result);
  if (found) {
    return Number(found[1]);
  }

  return result.split("\n").filter((line) => line.trim().length > 0).length;
}
