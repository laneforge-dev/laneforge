import { t } from "@/i18n";
import { todoStatus } from "./claudeTools";
import type { DiffLine } from "./DiffLine";
import { allLines, fileEdit, parseApplyPatch, parseUnifiedDiff, splitLines } from "./diffLines";
import type { FileEdit } from "./FileEdit";
import { asObject, num, parseJson, parseObject, str, type JsonObject } from "./jsonValues";
import type { NormalizedTool } from "./NormalizedTool";
import type { ToolDetail } from "./ToolDetail";
import type { ToolPayload } from "./ToolPayload";

export function normalizeCodex(payload: ToolPayload): NormalizedTool | null {
  const result = codexDetail(payload);
  return result ? { name: payload.name, label: result.label, target: null, isError: payload.isError, detail: result.detail } : null;
}

function codexDetail(payload: ToolPayload): { label: string; detail: ToolDetail } | null {
  const input = parseObject(payload.input);
  switch (payload.name) {
    case "commandExecution":
      return command(input, parseObject(payload.resultData), payload.result);
    case "exec": {
      const code = str(input, "code");
      return code ? { label: t("agent.timeline.codexTool.script"), detail: commandDetail(code, null, parseObject(payload.resultData), payload.result) } : null;
    }
    case "fileChange": {
      const files = fileChanges(parseJson(payload.input));
      return files ? { label: t("agent.timeline.codexTool.edit"), detail: { kind: "edit", files } } : null;
    }
    case "apply_patch": {
      const patch = str(input, "patch");
      const files = patch ? parseApplyPatch(patch) : [];
      return files.length > 0 ? { label: t("agent.timeline.codexTool.edit"), detail: { kind: "edit", files } } : null;
    }
    case "webSearch":
      return webSearch(input, payload.input, payload.result);
    case "web.run": {
      const queries = Array.isArray(input?.search_query) ? input.search_query.map(asObject) : [];
      const query = queries.map((entry) => str(entry, "q")).find(Boolean);
      return query
        ? { label: t("agent.timeline.codexTool.webSearch"), detail: { kind: "web", operation: "search", target: query, detail: null, output: payload.result } }
        : null;
    }
    case "update_plan": {
      if (!Array.isArray(input?.plan)) {
        return null;
      }

      const items = input.plan.map(asObject).flatMap((step) => {
        const text = str(step, "step");
        return text ? [{ text, status: todoStatus(str(step, "status")) }] : [];
      });
      return { label: t("agent.timeline.codexTool.plan"), detail: { kind: "todo", items } };
    }
    default:
      return null;
  }
}

function command(input: JsonObject | null, data: JsonObject | null, result: string | null): { label: string; detail: ToolDetail } | null {
  const text = str(input, "command");
  if (!text) {
    return null;
  }

  const actions = Array.isArray(data?.commandActions) ? data.commandActions.map(asObject) : [];
  const action = actions.length === 1 ? actions[0] : null;
  switch (action?.type) {
    case "read": {
      const path = str(action, "path", "name");
      if (path) {
        return { label: t("agent.timeline.codexTool.read"), detail: { kind: "read", path, range: null, output: result } };
      }

      break;
    }
    case "search": {
      const query = str(action, "query");
      if (query) {
        return {
          label: t("agent.timeline.codexTool.search"),
          detail: { kind: "search", query, scope: str(action, "path"), matches: null, unit: "lines", truncated: false, output: result }
        };
      }

      break;
    }
    case "listFiles":
      return {
        label: t("agent.timeline.codexTool.list"),
        detail: { kind: "search", query: str(action, "path") ?? ".", scope: null, matches: null, unit: "files", truncated: false, output: result }
      };
  }

  return { label: t("agent.timeline.codexTool.run"), detail: commandDetail(text, str(input, "cwd"), data, result) };
}

function commandDetail(text: string, cwd: string | null, data: JsonObject | null, result: string | null): ToolDetail {
  return {
    kind: "command",
    command: text,
    cwd,
    description: null,
    exitCode: num(data, "exitCode"),
    durationMs: num(data, "durationMs"),
    output: result
  };
}

function fileChanges(value: unknown): FileEdit[] | null {
  if (!Array.isArray(value)) {
    return null;
  }

  const files = value.map(asObject).flatMap((change) => {
    const path = str(change, "path");
    if (!path) {
      return [];
    }

    const kind = asObject(change?.kind);
    const type = str(kind, "type") ?? "update";
    const movePath = str(kind, "move_path");
    const diff = typeof change?.diff === "string" ? change.diff : "";
    const hasHunks = /^@@ /m.test(diff);
    if (type === "add") {
      return [fileEdit(path, "add", hasHunks ? parseUnifiedDiff(diff) : allLines(diff, "add"))];
    }

    if (type === "delete") {
      return [fileEdit(path, "delete", hasHunks ? parseUnifiedDiff(diff) : allLines(diff, "remove"))];
    }

    const lines = hasHunks ? parseUnifiedDiff(diff) : prefixedLines(diff);
    return [fileEdit(path, movePath ? "move" : "update", lines, movePath)];
  });
  return files.length > 0 ? files : null;
}

function prefixedLines(diff: string): DiffLine[] {
  if (diff.length === 0) {
    return [];
  }

  return splitLines(diff).map((line) => {
    const kind = line.startsWith("+") ? "add" : line.startsWith("-") ? "remove" : "context";
    return { kind, text: kind === "context" ? line.replace(/^ /, "") : line.slice(1), oldNumber: null, newNumber: null };
  });
}

function webSearch(input: JsonObject | null, raw: string | null, result: string | null): { label: string; detail: ToolDetail } | null {
  const action = asObject(input?.action);
  const url = str(action, "url");
  switch (action?.type) {
    case "openPage":
    case "open_page":
      return url ? { label: t("agent.timeline.codexTool.openPage"), detail: { kind: "web", operation: "open", target: url, detail: null, output: result } } : null;
    case "findInPage":
    case "find_in_page":
      return url
        ? { label: t("agent.timeline.codexTool.findInPage"), detail: { kind: "web", operation: "find", target: url, detail: str(action, "pattern"), output: result } }
        : null;
  }

  const query = str(input, "query") ?? str(action, "query") ?? (input ? null : raw);
  return query ? { label: t("agent.timeline.codexTool.webSearch"), detail: { kind: "web", operation: "search", target: query, detail: null, output: result } } : null;
}
