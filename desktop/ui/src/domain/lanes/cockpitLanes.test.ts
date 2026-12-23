import { describe, expect, it } from "vitest";
import type { AgentEvent } from "../../api/types/agents";
import { event } from "../../test/fixtures";
import { chatTail } from "./cockpitLanes";

function longRun(turns: number): AgentEvent[] {
  const events: AgentEvent[] = [];
  let sequence = 0;
  for (let turn = 0; turn < turns; turn++) {
    events.push(event(++sequence, { kind: "Prompt", text: `Prompt ${turn}` }));
    events.push(event(++sequence, { kind: "Thinking", text: "Thinking" }));
    events.push(event(++sequence, { kind: "ToolUse", toolName: "Bash", toolUseId: `use-${turn}`, toolInput: JSON.stringify({ command: `run ${turn}` }) }));
    events.push(event(++sequence, { kind: "Usage", text: null }));
    events.push(event(++sequence, { kind: "ToolResult", toolUseId: `use-${turn}`, text: "ok", isError: turn % 3 === 0 }));
    events.push(event(++sequence, { kind: "FileChange", filePath: `src/file-${turn}.ts` }));
    events.push(event(++sequence, { kind: "Text", text: `Answer ${turn}` }));
  }

  return events;
}

function fullTail(events: AgentEvent[], limit: number) {
  return chatTail(events, events.length).slice(-limit);
}

describe("chatTail", () => {
  it("shows_tool_paths_relative_to_the_lane_and_keeps_the_absolute_path", () => {
    const events = [
      event(1, { kind: "ToolUse", toolName: "Write", toolUseId: "write", toolInput: JSON.stringify({ file_path: "/private/tmp/w/alpha/docs/notes.md", content: "hi" }) }),
      event(2, { kind: "ToolResult", toolUseId: "write", text: "ok" })
    ];

    const [tool] = chatTail(events, 4, "/tmp/w/alpha");

    expect(tool).toMatchObject({ kind: "tool", detail: "docs/notes.md", path: "/private/tmp/w/alpha/docs/notes.md" });
  });

  it("matches_the_full_conversation_for_a_long_run", () => {
    const events = longRun(80);

    expect(chatTail(events, 12)).toEqual(fullTail(events, 12));
  });

  it("pairs_a_tool_result_with_a_tool_use_far_back", () => {
    const events = [
      event(1, { kind: "ToolUse", toolName: "Bash", toolUseId: "slow", toolInput: JSON.stringify({ command: "build" }) }),
      ...Array.from({ length: 200 }, (_, index) => event(index + 2, { kind: "Thinking", text: "Waiting" })),
      event(202, { kind: "ToolResult", toolUseId: "slow", text: "done", isError: true }),
      event(203, { kind: "Text", text: "Built." })
    ];

    expect(chatTail(events, 2)).toEqual(fullTail(events, 2));
  });

  it("returns_everything_when_the_run_is_short", () => {
    const events = longRun(2);

    expect(chatTail(events, 12)).toEqual(fullTail(events, 12));
    expect(chatTail([], 12)).toEqual([]);
  });
});
