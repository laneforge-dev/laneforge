import type { AgentAttachment, AgentEvent } from "../../../api/types/agents";
import type { AgentMediaReference } from "../../../api/types/media";
import { modeLabel } from "../../agents/modeLabels";
import { resolutionText } from "./resolutionText";

export type TimelineItem =
  | { kind: "prompt"; key: string; text: string; sessionId: string; attachments: AgentAttachment[] }
  | { kind: "text"; key: string; text: string; media: AgentMediaReference[] }
  | { kind: "thinking"; key: string; text: string }
  | {
      kind: "tool";
      key: string;
      name: string;
      input: string | null;
      result: string | null;
      resultData: string | null;
      isError: boolean;
      media: AgentMediaReference[];
    }
  | { kind: "files"; key: string; paths: string[]; media: AgentMediaReference[] }
  | { kind: "error"; key: string; text: string }
  | {
      kind: "turn";
      key: string;
      costUsd: number | null;
      estimated: boolean;
      inputTokens: number | null;
      outputTokens: number | null;
      cachedTokens: number | null;
    }
  | { kind: "status"; key: string; text: string };

export type EntrySide = "user" | "agent";

export function entrySide(item: TimelineItem): EntrySide {
  return item.kind === "prompt" ? "user" : "agent";
}

function isPerCallUsage(event: AgentEvent): boolean {
  return Boolean(event.usage?.occurredAt);
}

export function buildTimeline(events: AgentEvent[]): TimelineItem[] {
  const items: TimelineItem[] = [];
  const tools = new Map<string, Extract<TimelineItem, { kind: "tool" }>>();

  for (const event of events) {
    const key = String(event.sequence);
    switch (event.kind) {
      case "Prompt":
        items.push({ kind: "prompt", key, text: event.text ?? "", sessionId: event.sessionId, attachments: event.attachments ?? [] });
        break;
      case "Text":
        if (event.text) {
          items.push({ kind: "text", key, text: event.text, media: event.media ?? [] });
        }
        break;
      case "Thinking":
        if (event.text) {
          items.push({ kind: "thinking", key, text: event.text });
        }
        break;
      case "ToolUse": {
        const name = event.toolName ?? "tool";
        const input = event.toolInput ?? event.text;
        const existing = event.toolUseId ? tools.get(event.toolUseId) : undefined;
        if (existing) {
          existing.name = name;
          existing.input = input;
          addMedia(existing.media, event.media);
          break;
        }

        const tool = { kind: "tool" as const, key, name, input, result: null, resultData: null, isError: false, media: [...(event.media ?? [])] };
        items.push(tool);
        if (event.toolUseId) {
          tools.set(event.toolUseId, tool);
        }
        break;
      }
      case "ToolResult": {
        const tool = event.toolUseId ? tools.get(event.toolUseId) : undefined;
        if (tool) {
          tool.result = event.text;
          tool.resultData = event.toolResultData ?? tool.resultData;
          tool.isError = event.isError;
          addMedia(tool.media, event.media);
        } else {
          items.push({
            kind: "tool",
            key,
            name: "result",
            input: null,
            result: event.text,
            resultData: event.toolResultData,
            isError: event.isError,
            media: event.media ?? []
          });
        }
        break;
      }
      case "FileChange": {
        const last = items.at(-1);
        if (event.filePath && last?.kind === "files") {
          if (!last.paths.includes(event.filePath)) {
            last.paths.push(event.filePath);
          }
          addMedia(last.media, event.media);
        } else if (event.filePath) {
          items.push({ kind: "files", key, paths: [event.filePath], media: [...(event.media ?? [])] });
        }
        break;
      }
      case "Error":
        items.push({ kind: "error", key, text: event.text ?? "Something went wrong." });
        break;
      case "Usage":
        if (!isPerCallUsage(event)) {
          items.push({
            kind: "turn",
            key,
            costUsd: event.costUsd,
            estimated: event.costSource === "Estimated",
            inputTokens: event.inputTokens,
            outputTokens: event.outputTokens,
            cachedTokens: event.usage ? event.usage.cachedInputTokens : null
          });
        }
        break;
      case "Cleared":
        items.push({ kind: "status", key, text: "Conversation cleared" });
        break;
      case "InputResolved": {
        const text = event.text || (event.inputResolution ? resolutionText(event.inputResolution) : null);
        if (text) {
          items.push({ kind: "status", key, text });
        }
        break;
      }
      case "ModeChanged":
        items.push({ kind: "status", key, text: `Mode: ${modeLabel(event.text)}` });
        break;
      case "Status":
        if (event.status === "Stopped" || event.status === "Failed") {
          items.push({ kind: "status", key, text: event.status === "Stopped" ? "Agent stopped" : "Agent failed" });
        }
        break;
    }
  }

  return items;
}

function addMedia(target: AgentMediaReference[], media: AgentMediaReference[] | undefined): void {
  for (const entry of media ?? []) {
    if (!target.some((existing) => existing.id === entry.id)) {
      target.push(entry);
    }
  }
}
