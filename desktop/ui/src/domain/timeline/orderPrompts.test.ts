import { describe, expect, it } from "vitest";
import type { AgentEvent, AgentSessionStatus } from "../../api/types/agents";
import { event } from "../../test/fixtures";
import { buildTimeline, type TimelineItem } from "./buildTimeline";

type Step = Partial<AgentEvent>;

const prompt = (text: string): Step => ({ kind: "Prompt", text });
const text = (value: string): Step => ({ kind: "Text", text: value });
const status = (value: AgentSessionStatus): Step => ({ kind: "Status", status: value });
const toolUse = (id: string): Step => ({ kind: "ToolUse", toolName: "Bash", toolUseId: id, toolInput: "{}" });
const toolResult = (id: string): Step => ({ kind: "ToolResult", toolUseId: id, text: "ok" });
const usage: Step = { kind: "Usage", costUsd: 0.01, inputTokens: 1, outputTokens: 1 };
const interrupted: Step = { kind: "Interrupted" };
const ended = [usage, status("Idle")];
const running = [prompt("Essay"), status("Running"), text("Part 1")];

function timeline(steps: Step[], agentId = "claude-code") {
  return buildTimeline(steps.map((step, index) => event(index + 1, step)), null, { agentId, kind: "Managed" });
}

function labels(items: TimelineItem[]): string[] {
  return items.map((item) => {
    switch (item.kind) {
      case "prompt":
        return `> ${item.text}${item.queued ? " (queued)" : ""}${item.unread ? " (not read)" : ""}`;
      case "text":
      case "status":
        return item.text;
      case "tool":
        return `tool ${item.key}`;
      default:
        return item.kind;
    }
  });
}

function order(steps: Step[], agentId?: string): string[] {
  return labels(timeline(steps, agentId));
}

describe("orderPrompts", () => {
  it("keeps_a_queued_message_below_the_running_reply", () => {
    expect(order([...running, prompt("Also this"), text("Part 2")])).toEqual(["> Essay", "Part 1", "Part 2", "> Also this (queued)"]);
  });

  it("places_a_queued_message_before_the_reply_that_starts_for_it", () => {
    const steps = [...running, prompt("Also this"), text("Part 2"), ...ended, status("Running"), text("Answer"), ...ended];

    expect(order(steps)).toEqual(["> Essay", "Part 1", "Part 2", "turn", "> Also this", "Answer", "turn"]);
    expect(timeline(steps).flatMap((item) => (item.kind === "prompt" ? [item.duringTurn] : []))).toEqual([false, true]);
  });

  it("places_messages_that_one_reply_answers_together", () => {
    expect(order([...running, prompt("Two"), prompt("Three"), text("Part 2"), ...ended, status("Running"), text("Both"), ...ended])).toEqual([
      "> Essay", "Part 1", "Part 2", "turn", "> Two", "> Three", "Both", "turn"
    ]);
  });

  it("places_a_message_read_between_tool_calls_before_the_next_output", () => {
    const steps = [prompt("Fix"), status("Running"), toolUse("a"), toolUse("b"), prompt("Also this"), toolResult("a"), toolResult("b"), text("Now both")];

    expect(order(steps)).toEqual(["> Fix", "tool 3", "tool 4", "> Also this", "Now both"]);
    expect(order([...steps, ...ended])).toEqual(["> Fix", "tool 3", "tool 4", "> Also this", "Now both", "turn"]);
  });

  it("waits_until_every_open_tool_call_is_done", () => {
    expect(order([prompt("Fix"), status("Running"), toolUse("a"), prompt("Also this"), toolUse("b"), toolResult("b"), toolUse("c")])).toEqual([
      "> Fix", "tool 3", "tool 5", "tool 7", "> Also this (queued)"
    ]);
  });

  it("keeps_the_stopped_footer_with_the_stopped_reply", () => {
    expect(order([...running, prompt("Also this"), interrupted, text("Part 2"), ...ended, status("Running"), text("Answer")])).toEqual([
      "> Essay", "Part 1", "Part 2", "turn", "> Also this", "Answer"
    ]);
  });

  it("places_a_codex_message_before_the_next_message_of_the_same_reply", () => {
    expect(order([...running, prompt("Also this"), text("Part 2"), text("Answer"), ...ended], "codex")).toEqual([
      "> Essay", "Part 1", "Part 2", "> Also this", "Answer", "turn"
    ]);
  });

  it("places_a_codex_message_before_the_last_text_when_nothing_else_shows_where_it_was_read", () => {
    expect(order([...running, prompt("Also this"), text("Answer"), ...ended], "codex")).toEqual(["> Essay", "Part 1", "> Also this", "Answer", "turn"]);
  });

  it("places_a_codex_message_before_its_own_turn", () => {
    expect(order([...running, prompt("Also this"), text("Part 2"), ...ended, status("Running"), text("Answer")], "codex")).toEqual([
      "> Essay", "Part 1", "Part 2", "turn", "> Also this", "Answer"
    ]);
  });

  it("leaves_a_message_that_was_never_read_below_its_reply", () => {
    expect(order([...running, prompt("Also this"), text("Part 2"), status("Stopped"), prompt("Again"), status("Running"), text("Answer")])).toEqual([
      "> Essay", "Part 1", "Part 2", "> Also this (not read)", "Agent stopped", "> Again", "Answer"
    ]);
  });

  it("marks_a_message_as_not_read_when_the_agent_fails_before_reading_it", () => {
    expect(order([...running, prompt("Also this"), status("Failed")])).toEqual(["> Essay", "Part 1", "> Also this (not read)", "Agent failed"]);
  });

  it("does_not_call_a_message_unread_when_the_agent_may_have_read_it", () => {
    const afterTool = [...running, toolUse("a"), prompt("Also this"), toolResult("a"), status("Failed")];

    expect(order(afterTool)).toContain("> Also this");
    expect(order([...running, prompt("Also this"), status("Failed")], "codex")).toContain("> Also this");
  });

  it("leaves_terminal_sessions_in_their_recorded_order", () => {
    expect(order([prompt("Fix"), text("Part 1"), prompt("Also this"), text("Answer")])).toEqual(["> Fix", "Part 1", "> Also this", "Answer"]);
  });

  it("does_not_pretend_that_a_stopped_codex_reply_answered_a_message", () => {
    expect(order([...running, prompt("Also this"), text("Part 2"), interrupted, ...ended], "codex")).toEqual(["> Essay", "Part 1", "Part 2", "turn", "> Also this"]);
  });

  it.each([
    ["Managed", ["Part 5", "Part 7", "> Also this (queued)"]],
    ["Observed", ["Part 5", "> Also this", "Part 7"]]
  ] as const)("knows_from_a_%s_session_whether_a_page_starts_inside_a_reply", (kind, expected) => {
    const page = [event(5, text("Part 5")), event(6, prompt("Also this")), event(7, text("Part 7"))];

    expect(labels(buildTimeline(page, null, { agentId: "claude-code", kind }))).toEqual(expected);
  });

  it("leaves_the_imported_part_of_a_continued_session_in_its_recorded_order", () => {
    const recorded: Step = { kind: "Usage", usage: { model: null, inputTokens: 1, cachedInputTokens: 0, cacheWriteTokens: 0, outputTokens: 1, reasoningTokens: 0, contextTokens: null, contextWindow: null, occurredAt: "2026-11-24T10:00:00Z" } };
    const page = [event(5, text("Part 5")), event(6, recorded), event(7, prompt("Next")), event(8, text("Answer"))];

    expect(labels(buildTimeline(page, null, { agentId: "claude-code", kind: "Managed" }))).toEqual(["Part 5", "> Next", "Answer"]);
  });

  it("leaves_a_message_sent_after_the_reply_in_place", () => {
    expect(order([...running, ...ended, prompt("Next"), status("Running"), text("Answer"), ...ended])).toEqual(["> Essay", "Part 1", "turn", "> Next", "Answer", "turn"]);
  });
});
