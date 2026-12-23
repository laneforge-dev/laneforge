import type { AgentEvent } from "../../../api/types/agents";
import type { AgentMediaReference } from "../../../api/types/media";
import { entrySide, type EntrySide, type TimelineItem } from "../../../domain/timeline/buildTimeline";
import { imageGenerationTool } from "./readImageGeneration";

type ToolItem = Extract<TimelineItem, { kind: "tool" }>;
type ThinkingItem = Extract<TimelineItem, { kind: "thinking" }>;
export type Approval = "allowed" | "denied" | "pending";

export interface PendingApprovals {
  toolUseIds: ReadonlySet<string>;
}

interface ToolEntry {
  item: ToolItem;
  approval: Approval | null;
}

export type GroupEntry = { kind: "tool"; entry: ToolEntry } | { kind: "thinking"; item: ThinkingItem };

interface RowBase {
  key: string;
  side: EntrySide;
  speaker: boolean;
  turnStart: boolean;
}

export type ChatRow =
  | (RowBase & { kind: "item"; item: TimelineItem; muted: boolean })
  | (RowBase & { kind: "tool"; entry: ToolEntry })
  | (RowBase & { kind: "tools"; entries: GroupEntry[] })
  | (RowBase & { kind: "changes"; paths: string[]; media: AgentMediaReference[] });

type Draft =
  | { kind: "item"; key: string; item: TimelineItem; muted: boolean }
  | { kind: "group"; key: string; entries: GroupEntry[] }
  | { kind: "changes"; key: string; paths: string[]; media: AgentMediaReference[] };

function isGroupable(item: TimelineItem): item is ToolItem {
  return item.kind === "tool" && item.name !== imageGenerationTool && !item.media.some((entry) => entry.sources.includes("Sent"));
}

function approvalOf(event: AgentEvent | undefined): Approval | null {
  const resolution = event?.kind === "InputResolved" ? event.inputResolution : null;
  if (!resolution || resolution.kind !== "Approval" || !resolution.decision) {
    return null;
  }

  return resolution.decision === "Deny" ? "denied" : "allowed";
}

function splitTurns(items: TimelineItem[]): TimelineItem[][] {
  const turns: TimelineItem[][] = [];
  for (const item of items) {
    if (item.kind === "prompt" || item.kind === "divider" || turns.length === 0) {
      turns.push([item]);
    } else {
      turns[turns.length - 1].push(item);
    }
  }

  return turns;
}

function attachApprovals(turn: TimelineItem[], events: Map<string, AgentEvent>): { items: TimelineItem[]; approvals: Map<string, Approval> } {
  const approvals = new Map<string, Approval>();
  const items: TimelineItem[] = [];
  turn.forEach((item, index) => {
    const approval = item.kind === "status" ? approvalOf(events.get(item.key)) : null;
    if (!approval) {
      items.push(item);
      return;
    }

    const before = turn.slice(0, index).reverse().find((candidate) => candidate.kind === "tool" && !approvals.has(candidate.key));
    const target = before ?? turn.slice(index + 1).find((candidate) => candidate.kind === "tool" && !approvals.has(candidate.key));
    if (target) {
      approvals.set(target.key, approval);
    } else {
      items.push(item);
    }
  });
  return { items, approvals };
}

function draftTurn(turn: TimelineItem[], events: Map<string, AgentEvent>, pendingKey: string | null): Draft[] {
  const { items, approvals } = attachApprovals(turn, events);
  if (pendingKey !== null && !approvals.has(pendingKey)) {
    approvals.set(pendingKey, "pending");
  }
  const files = items.filter((item): item is Extract<TimelineItem, { kind: "files" }> => item.kind === "files");
  const lastText = items.filter((item) => item.kind === "text").at(-1);
  const drafts: Draft[] = [];
  let group: Extract<Draft, { kind: "group" }> | null = null;

  for (const item of items) {
    if (item.kind === "files") {
      continue;
    }

    if (isGroupable(item) || (item.kind === "thinking" && group)) {
      const entry: GroupEntry = item.kind === "thinking" ? { kind: "thinking", item } : { kind: "tool", entry: { item, approval: approvals.get(item.key) ?? null } };
      if (group) {
        group.entries.push(entry);
      } else {
        group = { kind: "group", key: item.key, entries: [entry] };
        drafts.push(group);
      }
      continue;
    }

    group = null;
    if (item.kind === "turn" && files.length > 0) {
      drafts.push(changesOf(files));
      files.length = 0;
    }
    drafts.push({ kind: "item", key: item.key, item, muted: item.kind === "text" && item !== lastText });
  }

  if (files.length > 0) {
    drafts.push(changesOf(files));
  }

  return drafts;
}

function changesOf(files: Extract<TimelineItem, { kind: "files" }>[]): Extract<Draft, { kind: "changes" }> {
  const paths: string[] = [];
  const media: AgentMediaReference[] = [];
  for (const file of files) {
    file.paths.forEach((path) => !paths.includes(path) && paths.push(path));
    file.media.forEach((entry) => !media.some((existing) => existing.id === entry.id) && media.push(entry));
  }

  return { kind: "changes", key: `changes-${files[0].key}`, paths, media };
}

function toRow(draft: Draft, base: RowBase): ChatRow {
  switch (draft.kind) {
    case "item":
      return { ...base, kind: "item", item: draft.item, muted: draft.muted };
    case "changes":
      return { ...base, kind: "changes", paths: draft.paths, media: draft.media };
    case "group": {
      const [first] = draft.entries;
      if (draft.entries.length === 1 && first.kind === "tool") {
        return { ...base, kind: "tool", entry: first.entry };
      }
      return { ...base, kind: "tools", entries: draft.entries };
    }
  }
}

function pendingToolKey(items: TimelineItem[], events: AgentEvent[], pending: PendingApprovals | null): string | null {
  if (!pending) {
    return null;
  }

  const tools = new Set(items.filter((item) => item.kind === "tool").map((item) => item.key));
  const matched = events.find((event) => event.kind === "ToolUse" && event.toolUseId && pending.toolUseIds.has(event.toolUseId) && tools.has(String(event.sequence)));
  if (matched) {
    return String(matched.sequence);
  }

  for (let index = items.length - 1; index >= 0; index -= 1) {
    const item = items[index];
    if (item.kind === "prompt" && item.queued) {
      continue;
    }
    if (item.kind === "prompt" || item.kind === "divider") {
      return null;
    }
    if (item.kind === "tool" && item.result === null) {
      return item.key;
    }
  }

  return null;
}

export function chatRows(items: TimelineItem[], events: AgentEvent[], pending: PendingApprovals | null = null): ChatRow[] {
  const byKey = new Map(events.map((event) => [String(event.sequence), event]));
  const pendingKey = pendingToolKey(items, events, pending);
  const rows: ChatRow[] = [];
  let previousSide: EntrySide | null = null;
  for (const turn of splitTurns(items)) {
    draftTurn(turn, byKey, pendingKey !== null && turn.some((item) => item.key === pendingKey) ? pendingKey : null).forEach((draft, index) => {
      const side: EntrySide = draft.kind === "item" ? entrySide(draft.item) : "agent";
      const speakerKind = draft.kind !== "item" || (draft.item.kind !== "divider" && draft.item.kind !== "status" && draft.item.kind !== "turn");
      const speaker = speakerKind && side !== previousSide;
      if (speakerKind) {
        previousSide = side;
      }
      if (draft.kind === "item" && draft.item.kind === "divider") {
        previousSide = null;
      }
      rows.push(toRow(draft, { key: draft.key, side, speaker, turnStart: index === 0 && rows.length > 0 }));
    });
  }

  return rows;
}

export function rowItemKeys(row: ChatRow): string[] {
  switch (row.kind) {
    case "item":
      return [row.item.key];
    case "tool":
      return [row.entry.item.key];
    case "tools":
      return row.entries.map((entry) => (entry.kind === "tool" ? entry.entry.item.key : entry.item.key));
    case "changes":
      return [];
  }
}
