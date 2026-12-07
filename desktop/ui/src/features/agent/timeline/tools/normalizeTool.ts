import { normalizeClaude } from "./claudeTools";
import { normalizeCodex } from "./codexTools";
import { fieldsOf, parseJson, parseObject, prettyJson } from "./jsonValues";
import type { NormalizedTool } from "./NormalizedTool";
import type { ToolDetail } from "./ToolDetail";
import type { ToolPayload } from "./ToolPayload";

export function normalizeTool(payload: ToolPayload): NormalizedTool {
  const tool = normalizeClaude(payload) ?? normalizeCodex(payload) ?? normalizeMcp(payload) ?? generic(payload);
  return { ...tool, target: targetOf(tool.detail) };
}

export function toolSummary(name: string, input: string | null): { label: string; target: string | null } {
  const tool = normalizeTool({ name, input, result: null, resultData: null, isError: false });
  return { label: tool.label, target: tool.target };
}

function normalizeMcp(payload: ToolPayload): NormalizedTool | null {
  if (!payload.name.startsWith("mcp__")) {
    return null;
  }

  const [server, ...rest] = payload.name.slice("mcp__".length).split("__");
  const tool = rest.join("__") || server;
  const input = parseObject(payload.input);
  return {
    name: payload.name,
    label: rest.length > 0 ? `${server} · ${tool}` : tool,
    target: null,
    isError: payload.isError,
    detail: { kind: "mcp", server: rest.length > 0 ? server : null, tool, fields: input ? fieldsOf(input) : [], output: payload.result }
  };
}

function generic(payload: ToolPayload): NormalizedTool {
  const input = parseObject(payload.input);
  const parsed = input ? null : parseJson(payload.input);
  return {
    name: payload.name,
    label: payload.name,
    target: null,
    isError: payload.isError,
    detail: {
      kind: "generic",
      fields: input ? fieldsOf(input) : null,
      text: input ? null : parsed !== null && payload.input ? prettyJson(payload.input) : payload.input,
      output: payload.result
    }
  };
}

function targetOf(detail: ToolDetail): string | null {
  switch (detail.kind) {
    case "edit":
      return detail.files.length === 1 ? detail.files[0].path : `${detail.files.length} files`;
    case "command":
      return firstLine(detail.command);
    case "read":
      return detail.path;
    case "search":
      return detail.query;
    case "web":
      return detail.target;
    case "mcp":
      return firstLine(detail.fields[0]?.[1] ?? null);
    case "task":
      return detail.description ?? detail.agent;
    case "todo": {
      const done = detail.items.filter((item) => item.status === "completed").length;
      return `${done}/${detail.items.length} done`;
    }
    case "generic":
      return firstLine(detail.fields?.find(([, value]) => value.length > 0)?.[1] ?? detail.text);
  }
}

function firstLine(text: string | null): string | null {
  const line = text?.split("\n").find((candidate) => candidate.trim().length > 0)?.trim();
  return line ? line : null;
}
