import type { AgentEvent, AgentSession } from "../../api/types/agents";

export type TimelineAgent = Pick<AgentSession, "agentId" | "kind">;

interface PromptOrder {
  events: AgentEvent[];
  sentDuringTurn: ReadonlySet<number>;
  queued: ReadonlySet<number>;
  unread: ReadonlySet<number>;
}

interface WaitingPrompt {
  event: AgentEvent;
  sentAt: number;
}

const firstSequence = 1;

export function readsDuringTurn(agentId: string | undefined): boolean {
  return agentId === "codex";
}

function isOutput(event: AgentEvent): boolean {
  return event.kind === "ToolUse" || ((event.kind === "Text" || event.kind === "Thinking") && Boolean(event.text));
}

function isRecordedUsage(event: AgentEvent): boolean {
  return event.kind === "Usage" && Boolean(event.usage?.occurredAt);
}

class PromptOrderer {
  private readonly ordered: AgentEvent[] = [];
  private readonly sentDuringTurn = new Set<number>();
  private readonly unread = new Set<number>();
  private readonly openTools = new Set<string>();
  private readonly continuesAfterText: boolean;
  private waiting: WaitingPrompt[] = [];
  private turnOpen: boolean;
  private replying: boolean;
  private interrupted = false;
  private toolsDone = false;
  private lastTextAt: number | null = null;
  private lastOutput: AgentEvent["kind"] | null = null;

  constructor(agent: TimelineAgent | undefined, startsInTurn: boolean) {
    this.continuesAfterText = readsDuringTurn(agent?.agentId);
    this.turnOpen = startsInTurn;
    this.replying = startsInTurn;
  }

  add(event: AgentEvent): void {
    if (event.kind === "Prompt") {
      this.addPrompt(event);
      return;
    }

    if (event.kind === "Status") {
      this.addStatus(event);
      return;
    }

    if (event.kind === "Cleared") {
      this.settle();
      this.endTurn();
    } else if (event.kind === "Interrupted") {
      this.interrupted = true;
      this.lastTextAt = null;
    } else if (isRecordedUsage(event)) {
      this.replying = false;
    } else if (isOutput(event)) {
      this.noteOutput(event);
    }

    this.ordered.push(event);
    if (event.kind === "ToolResult") {
      this.noteToolResult(event);
    }
  }

  finish(): PromptOrder {
    const queued = new Set(this.turnOpen ? this.waiting.map(({ event }) => event.sequence) : []);
    if (this.turnOpen) {
      this.release();
    } else {
      this.settle();
    }

    return { events: this.ordered, sentDuringTurn: this.sentDuringTurn, queued, unread: this.unread };
  }

  private addPrompt(event: AgentEvent): void {
    if (this.turnOpen && this.replying) {
      if (this.waiting.length === 0) {
        this.forgetProgress();
      }
      this.sentDuringTurn.add(event.sequence);
      this.waiting.push({ event, sentAt: this.ordered.length });
      return;
    }

    this.settle();
    this.endTurn();
    this.turnOpen = true;
    this.ordered.push(event);
  }

  private addStatus(event: AgentEvent): void {
    if (event.status === "Running") {
      this.release();
      this.endTurn();
      this.turnOpen = true;
      this.replying = true;
    } else if (event.status === "Idle") {
      this.endTurn();
    } else {
      if (this.turnOpen) {
        this.noteUnread();
        this.release();
      }
      this.endTurn();
    }

    this.ordered.push(event);
  }

  private noteUnread(): void {
    if (!this.continuesAfterText && !this.toolsDone) {
      this.waiting.forEach(({ event }) => this.unread.add(event.sequence));
    }
  }

  private noteOutput(event: AgentEvent): void {
    const nextMessage = this.continuesAfterText && this.lastOutput === "Text" && event.kind !== "ToolUse";
    if (!this.interrupted && (this.toolsDone || nextMessage)) {
      this.release();
    }

    this.lastOutput = event.kind;
    if (event.kind === "Text" && !this.interrupted) {
      this.lastTextAt = this.ordered.length;
    }
    if (event.kind === "ToolUse" && event.toolUseId) {
      this.openTools.add(event.toolUseId);
    }
  }

  private noteToolResult(event: AgentEvent): void {
    if (event.toolUseId) {
      this.openTools.delete(event.toolUseId);
    }
    this.toolsDone = this.waiting.length > 0 && this.openTools.size === 0;
  }

  private endTurn(): void {
    this.turnOpen = false;
    this.replying = false;
    this.interrupted = false;
    this.toolsDone = false;
    this.openTools.clear();
  }

  private forgetProgress(): void {
    this.toolsDone = false;
    this.lastTextAt = null;
    this.lastOutput = null;
  }

  private release(): void {
    this.ordered.push(...this.waiting.map(({ event }) => event));
    this.waiting = [];
    this.forgetProgress();
  }

  private settle(): void {
    const readAt = this.continuesAfterText ? this.lastTextAt : null;
    if (readAt !== null) {
      const read = this.waiting.filter(({ sentAt }) => sentAt <= readAt);
      this.waiting = this.waiting.filter(({ sentAt }) => sentAt > readAt);
      this.ordered.splice(readAt, 0, ...read.map(({ event }) => event));
    }
    this.release();
  }
}

export function orderPrompts(events: AgentEvent[], agent?: TimelineAgent): PromptOrder {
  const first = events[0];
  const startsInTurn = agent?.kind === "Managed" && first !== undefined && first.sequence > firstSequence && first.kind !== "Prompt";
  const orderer = new PromptOrderer(agent, startsInTurn);
  events.forEach((event) => orderer.add(event));
  return orderer.finish();
}

export function withoutQueuedPrompts(events: AgentEvent[], agent: TimelineAgent): AgentEvent[] {
  const order = orderPrompts(events, agent);
  return order.events.filter((event) => !order.queued.has(event.sequence));
}
