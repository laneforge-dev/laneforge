import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { event } from "../../test/fixtures";
import { buildTimeline } from "../../domain/timeline/buildTimeline";
import { currentActivity } from "./agentActivity";
import { TimelineList } from "./TimelineList";
import { elapsed } from "./WorkingIndicator";

describe("agent activity", () => {
  it("elapsed_should_show_hours_after_an_hour", () => {
    const start = "2026-12-01T10:00:00Z";
    const at = (seconds: number) => Date.parse(start) + seconds * 1000;

    expect(elapsed(start, at(65))).toBe("1:05");
    expect(elapsed(start, at(4503))).toBe("1:15:03");
  });

  it("current_activity_should_name_a_running_codex_command", () => {
    const activity = currentActivity([
      event(1, { kind: "Prompt", text: "Run the tests" }),
      event(2, { kind: "ToolUse", toolName: "commandExecution", toolUseId: "c1", toolInput: JSON.stringify({ command: "dotnet test" }) })
    ]);

    expect(activity).toContain("dotnet test");
  });

  it("timeline_should_mark_a_prompt_sent_while_the_turn_runs", () => {
    const items = buildTimeline([
      event(1, { kind: "Prompt", text: "First" }),
      event(2, { kind: "Text", text: "Working" }),
      event(3, { kind: "Prompt", text: "Also this" }),
      event(4, { kind: "Usage", costUsd: 0.01, inputTokens: 1, outputTokens: 1 }),
      event(5, { kind: "Prompt", text: "Next turn" })
    ]);

    expect(items.flatMap((item) => (item.kind === "prompt" ? [[item.text, item.duringTurn]] : []))).toEqual([
      ["First", false],
      ["Also this", true],
      ["Next turn", false]
    ]);
  });

  it("timeline_list_should_animate_only_entries_that_arrive_after_it_showed", () => {
    const first = [event(1, { kind: "Prompt", text: "Hello" }), event(2, { kind: "Text", text: "Hi" })];
    const { rerender } = render(<TimelineList events={first} items={buildTimeline(first)} context={null} agentId="claude-code" />);

    expect(document.querySelectorAll("[data-arrived]")).toHaveLength(0);

    const next = [...first, event(3, { kind: "Prompt", text: "More" }), event(4, { kind: "Text", text: "Sure" })];
    rerender(<TimelineList events={next} items={buildTimeline(next)} context={null} agentId="claude-code" />);

    expect(screen.getByText("More").closest("li")).toHaveClass("chat-enter-user");
    expect(screen.getByText("Sure").closest("li")).toHaveClass("chat-enter-agent");
    expect(screen.getByText("Hello").closest("li")).not.toHaveAttribute("data-arrived");
  });

  it("current_activity_should_name_the_attempt_and_the_reason_of_a_retry", () => {
    const retry = (overrides: object) => currentActivity([event(1, { kind: "Retry", values: { attempt: "2", maxAttempts: "10", ...overrides } })]);

    expect(retry({ status: "529" })).toBe("Retrying, attempt 2 of 10: the API answered with error 529");
    expect(retry({})).toBe("Retrying, attempt 2 of 10: no response from the API");
  });
});
