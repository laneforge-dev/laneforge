import { describe, expect, it } from "vitest";
import { event } from "../../test/fixtures";
import { buildTimeline, entrySide } from "./buildTimeline";

describe("buildTimeline", () => {
  it("entrySide_should_put_prompts_on_user_side_and_everything_else_on_agent_side", () => {
    const items = buildTimeline([
      event(1, { kind: "Prompt", text: "Fix it" }),
      event(2, { kind: "Text", text: "On it." }),
      event(3, { kind: "Thinking", text: "Hmm" }),
      event(4, { kind: "ToolUse", toolName: "Bash", toolUseId: "t1", toolInput: "{}" }),
      event(5, { kind: "FileChange", filePath: "/w/a.ts" })
    ]);

    expect(items.map((item) => [item.kind, entrySide(item)])).toEqual([
      ["prompt", "user"],
      ["text", "agent"],
      ["thinking", "agent"],
      ["tool", "agent"],
      ["files", "agent"]
    ]);
    expect(entrySide({ kind: "turn", key: "9", costUsd: null, estimated: false, inputTokens: null, outputTokens: null, cachedTokens: null, stopped: false })).toBe("agent");
    expect(entrySide({ kind: "status", key: "10", text: "Agent stopped" })).toBe("agent");
    expect(entrySide({ kind: "error", key: "11", text: "boom" })).toBe("agent");
  });

  it("buildTimeline_should_show_turn_cost_but_skip_per_call_usage_from_logs", () => {
    const usage = {
      model: "gpt-5-codex",
      inputTokens: 100,
      cachedInputTokens: 400,
      cacheWriteTokens: 0,
      outputTokens: 20,
      reasoningTokens: 0,
      contextTokens: null,
      contextWindow: null,
      occurredAt: null
    };
    const items = buildTimeline([
      event(1, { kind: "Usage", costUsd: 0.01, costSource: "Estimated", inputTokens: 500, outputTokens: 20, usage }),
      event(2, { kind: "Usage", costUsd: 0.02, usage: { ...usage, occurredAt: "2026-11-24T10:00:00Z" } })
    ]);

    expect(items).toEqual([
      { kind: "turn", key: "1", costUsd: 0.01, estimated: true, inputTokens: 500, outputTokens: 20, cachedTokens: 400, stopped: false }
    ]);
  });

  it("buildTimeline_should_carry_the_model_that_replaced_the_chosen_one", () => {
    const usage = {
      model: "claude-sonnet-5-6",
      inputTokens: 1,
      cachedInputTokens: 0,
      cacheWriteTokens: 0,
      outputTokens: 1,
      reasoningTokens: 0,
      contextTokens: null,
      contextWindow: null,
      occurredAt: null,
      substituteModel: "claude-sonnet-5-6"
    };

    expect(buildTimeline([event(1, { kind: "Usage", usage })])).toMatchObject([{ kind: "turn", substituteModel: "claude-sonnet-5-6" }]);
  });

  it("buildTimeline_should_mark_a_turn_stopped_whether_usage_comes_before_or_after_the_interrupt", () => {
    const after = buildTimeline([
      event(1, { kind: "Prompt", text: "Fix it" }),
      event(2, { kind: "Interrupted" }),
      event(3, { kind: "Usage", costUsd: 0.01, inputTokens: 5, outputTokens: 1 })
    ]);
    const before = buildTimeline([
      event(1, { kind: "Prompt", text: "Fix it" }),
      event(2, { kind: "Usage", costUsd: 0.01, inputTokens: 5, outputTokens: 1 }),
      event(3, { kind: "Interrupted" })
    ]);

    for (const items of [after, before]) {
      expect(items.filter((item) => item.kind === "turn")).toEqual([expect.objectContaining({ costUsd: 0.01, stopped: true })]);
    }
  });

  it("buildTimeline_should_put_the_stopped_footer_after_the_partial_answer_that_arrives_late", () => {
    const items = buildTimeline([
      event(1, { kind: "Prompt", text: "Write an essay" }),
      event(2, { kind: "Interrupted" }),
      event(3, { kind: "Text", text: "Partial essay" }),
      event(4, { kind: "Usage", costUsd: 0.04, inputTokens: 5, outputTokens: 5 }),
      event(5, { kind: "Prompt", text: "Next" }),
      event(6, { kind: "Text", text: "Answer" })
    ]);

    expect(items.map((item) => item.kind)).toEqual(["prompt", "text", "turn", "prompt", "text"]);
    expect(items[2]).toEqual(expect.objectContaining({ costUsd: 0.04, stopped: true }));
  });

  it("buildTimeline_should_skip_retries_and_keep_the_final_error", () => {
    const items = buildTimeline([
      event(1, { kind: "Prompt", text: "Fix it" }),
      event(2, { kind: "Retry", text: "The API call failed. Retrying, attempt 1 of 2." }),
      event(3, { kind: "Retry", text: "The API call failed. Retrying, attempt 2 of 2." }),
      event(4, { kind: "Error", text: "API Error: Connection refused", isError: true })
    ]);

    expect(items.map((item) => item.kind)).toEqual(["prompt", "error"]);
  });

  it("buildTimeline_should_merge_tool_results_and_group_file_changes", () => {
    const items = buildTimeline([
      event(1, { kind: "Prompt", text: "Fix it" }),
      event(2, { kind: "Status", status: "Running" }),
      event(3, { kind: "ToolUse", toolName: "Edit", toolUseId: "t1", toolInput: "{\"file_path\":\"/w/a.ts\"}" }),
      event(4, { kind: "FileChange", filePath: "/w/a.ts" }),
      event(5, { kind: "FileChange", filePath: "/w/b.ts" }),
      event(6, { kind: "FileChange", filePath: "/w/a.ts" }),
      event(7, { kind: "ToolResult", toolUseId: "t1", text: "failed to apply", isError: true }),
      event(8, { kind: "Text", text: "Done." }),
      event(9, { kind: "Usage", costUsd: 0.1 }),
      event(10, { kind: "Status", status: "Stopped" })
    ]);

    expect(items.map((item) => item.kind)).toEqual(["prompt", "tool", "files", "text", "turn", "status"]);
    expect(items[1]).toMatchObject({ name: "Edit", result: "failed to apply", isError: true });
    expect(items[2]).toMatchObject({ paths: ["/w/a.ts", "/w/b.ts"] });
  });

  it("buildTimeline_should_replace_a_tool_call_reported_again_under_the_same_id", () => {
    const items = buildTimeline([
      event(1, { kind: "ToolUse", toolName: "apply_patch", toolUseId: "c1", toolInput: "{\"patch\":\"...\"}" }),
      event(2, { kind: "ToolUse", toolName: "fileChange", toolUseId: "c1", toolInput: "[]" }),
      event(3, { kind: "ToolResult", toolUseId: "c1", text: "Success.", toolResultData: "{\"exitCode\":0}" }),
      event(4, { kind: "ToolResult", toolUseId: "c1", text: "Again." })
    ]);

    expect(items).toEqual([
      { kind: "tool", key: "1", name: "fileChange", input: "[]", result: "Again.", resultData: "{\"exitCode\":0}", isError: false, media: [] }
    ]);
  });

  it("buildTimeline_should_show_dividers_for_cleared_conversation_and_mode_change", () => {
    const items = buildTimeline([
      event(1, { kind: "Prompt", text: "Fix it" }),
      event(2, { kind: "Cleared", status: "Idle" }),
      event(3, { kind: "ModeChanged", text: "plan" })
    ]);

    expect(items.slice(1)).toEqual([
      { kind: "divider", key: "2", text: "New session" },
      { kind: "status", key: "3", text: "Mode: Plan only" }
    ]);
  });

  it("buildTimeline_should_end_a_failed_turn_as_failed_below_its_reason", () => {
    const items = buildTimeline([
      event(1, { kind: "Prompt", text: "Fix it" }),
      event(2, { kind: "Usage", costUsd: 0.01, inputTokens: 5, outputTokens: 1 }),
      event(3, { kind: "Error", text: "API Error: 529 overloaded" }),
      event(4, { kind: "Status", status: "Idle" }),
      event(5, { kind: "Status", status: "Failed" })
    ]);

    expect(items.map((item) => item.kind)).toEqual(["prompt", "error", "turn"]);
    expect(items[1]).toMatchObject({ text: "API Error: 529 overloaded" });
    expect(items[2]).toMatchObject({ failed: true, costUsd: 0.01 });
  });

  it("buildTimeline_should_still_say_that_the_agent_failed_when_its_process_broke", () => {
    const items = buildTimeline([event(1, { kind: "Prompt", text: "Fix it" }), event(2, { kind: "Status", status: "Failed" })]);

    expect(items.at(-1)).toMatchObject({ kind: "status" });
  });

  it("buildTimeline_should_explain_a_session_that_can_not_be_resumed", () => {
    const items = buildTimeline([event(1, { kind: "Error", errorCode: "Agent.ResumeFailed", text: "No conversation found" })]);

    expect(items[0]).toMatchObject({ kind: "error", text: expect.stringMatching(/could not be resumed[^]*No conversation found/) });
  });
});
