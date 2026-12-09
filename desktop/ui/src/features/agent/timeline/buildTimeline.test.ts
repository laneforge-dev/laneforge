import { describe, expect, it } from "vitest";
import { event } from "../../../test/fixtures";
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
    expect(entrySide({ kind: "turn", key: "9", costUsd: null, estimated: false, inputTokens: null, outputTokens: null, cachedTokens: null })).toBe("agent");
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
      { kind: "turn", key: "1", costUsd: 0.01, estimated: true, inputTokens: 500, outputTokens: 20, cachedTokens: 400 }
    ]);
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
      { kind: "status", key: "2", text: "Conversation cleared" },
      { kind: "status", key: "3", text: "Mode: Plan only, no edits" }
    ]);
  });
});
