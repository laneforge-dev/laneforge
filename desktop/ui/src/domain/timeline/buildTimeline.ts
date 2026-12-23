import type { AgentAttachment, AgentEvent } from "../../api/types/agents";
import type { AgentMediaReference } from "../../api/types/media";
import { t, translate } from "@/i18n";
import { modeLabel } from "../lanes/modeLabels";
import { orderPrompts, type TimelineAgent } from "./orderPrompts";
import { resolutionText } from "./resolutionText";

export type TimelineItem =
  | { kind: "prompt"; key: string; text: string; sessionId: string; attachments: AgentAttachment[]; duringTurn: boolean; queued: boolean; unread: boolean }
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
      stopped: boolean;
      failed?: boolean;
      substituteModel?: string | null;
    }
  | { kind: "status"; key: string; text: string }
  | { kind: "divider"; key: string; text: string };

export type EntrySide = "user" | "agent";

export function entrySide(item: TimelineItem): EntrySide {
  return item.kind === "prompt" ? "user" : "agent";
}

export const resumeFailedCode = "Agent.ResumeFailed";

function errorText(event: AgentEvent): string {
  const generic = t("agent.timeline.error");
  const byCode = event.errorCode ? translate(event.errorCode, event.values ?? {}, generic) : generic;
  if (event.errorCode === resumeFailedCode) {
    return event.text ? `${byCode}\n${event.text}` : byCode;
  }

  return event.text || byCode;
}

const answerKinds: ReadonlySet<TimelineItem["kind"]> = new Set(["text", "thinking", "tool", "files", "error"]);

function isPerCallUsage(event: AgentEvent): boolean {
  return Boolean(event.usage?.occurredAt);
}

export function buildTimeline(events: AgentEvent[], laneRoot: string | null = null, agent?: TimelineAgent): TimelineItem[] {
  const order = orderPrompts(events, agent);
  const items: TimelineItem[] = [];
  const tools = new Map<string, Extract<TimelineItem, { kind: "tool" }>>();
  let turnItem: Extract<TimelineItem, { kind: "turn" }> | null = null;
  let turnOpen = false;
  let turnJustEnded = false;

  const failTurn = () => {
    if (turnItem) {
      items.splice(items.lastIndexOf(turnItem), 1);
    }
    return { ...(turnItem ?? { costUsd: null, estimated: false, inputTokens: null, outputTokens: null, cachedTokens: null, stopped: false }), kind: "turn" as const, failed: true };
  };

  const keepStoppedTurnLast = () => {
    const index = turnItem?.stopped ? items.lastIndexOf(turnItem) : -1;
    if (index >= 0 && index < items.length - 1) {
      items.splice(index, 1);
      items.push(turnItem!);
    }
  };

  for (const event of order.events) {
    const key = String(event.sequence);
    const before = items.length;
    const endsTurn = event.kind === "Status" && event.status === "Idle";
    switch (event.kind) {
      case "Prompt":
        turnItem = null;
        items.push({
          kind: "prompt",
          key,
          text: event.text ?? "",
          sessionId: event.sessionId,
          attachments: event.attachments ?? [],
          duringTurn: turnOpen || order.sentDuringTurn.has(event.sequence),
          queued: order.queued.has(event.sequence),
          unread: order.unread.has(event.sequence)
        });
        turnOpen = true;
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
        items.push({ kind: "error", key, text: errorText(event) });
        break;
      case "Usage":
        if (!isPerCallUsage(event)) {
          const usage = {
            costUsd: event.costUsd,
            estimated: event.costSource === "Estimated",
            inputTokens: event.inputTokens,
            outputTokens: event.outputTokens,
            cachedTokens: event.usage ? event.usage.cachedInputTokens : null,
            substituteModel: event.usage?.substituteModel
          };
          turnOpen = false;
          if (turnItem?.stopped && turnItem.costUsd === null && turnItem.inputTokens === null) {
            Object.assign(turnItem, usage);
          } else {
            turnItem = { kind: "turn", key, ...usage, stopped: false };
            items.push(turnItem);
          }
        }
        break;
      case "Interrupted":
        turnOpen = false;
        if (turnItem) {
          turnItem.stopped = true;
        } else {
          turnItem = { kind: "turn", key, costUsd: null, estimated: false, inputTokens: null, outputTokens: null, cachedTokens: null, stopped: true };
          items.push(turnItem);
        }
        break;
      case "Cleared":
        turnOpen = false;
        items.push({ kind: "divider", key, text: t("agent.timeline.cleared") });
        break;
      case "InputResolved": {
        const text = event.text || (event.inputResolution ? resolutionText(event.inputResolution, laneRoot) : null);
        if (text) {
          items.push({ kind: "status", key, text });
        }
        break;
      }
      case "ModeChanged":
        items.push({ kind: "status", key, text: t("agent.timeline.modeChanged", { mode: modeLabel(event.text) }) });
        break;
      case "Status":
        if (event.status !== "Running" && event.status !== "Starting") {
          turnOpen = false;
        }
        if (event.status === "Failed" && turnJustEnded) {
          turnItem = { key, ...failTurn() };
          items.push(turnItem);
        } else if (event.status === "Stopped" || (event.status === "Failed" && !turnItem?.failed)) {
          items.push({ kind: "status", key, text: event.status === "Stopped" ? t("agent.timeline.agentStopped") : t("agent.timeline.agentFailed") });
        }
        break;
    }
    if (items.length > before && answerKinds.has(items.at(-1)!.kind)) {
      keepStoppedTurnLast();
    }
    turnJustEnded = endsTurn;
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
