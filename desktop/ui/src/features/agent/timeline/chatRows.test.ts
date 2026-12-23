import { describe, expect, it } from "vitest";
import { buildTimeline } from "../../../domain/timeline/buildTimeline";
import { event } from "../../../test/fixtures";
import { chatRows, type Approval, type ChatRow } from "./chatRows";

const events = [
  event(1, { kind: "Prompt", text: "Run the checks" }),
  event(2, { kind: "ToolUse", toolName: "Bash", toolUseId: "tool-1", toolInput: JSON.stringify({ command: "pnpm lint" }) }),
  event(3, { kind: "ToolResult", toolUseId: "tool-1", text: "ok" }),
  event(4, { kind: "Text", text: "Lint passed." }),
  event(5, { kind: "ToolUse", toolName: "Bash", toolUseId: "tool-2", toolInput: JSON.stringify({ command: "pnpm test" }) })
];

function approvals(rows: ChatRow[]): Record<string, Approval | null> {
  return Object.fromEntries(
    rows.flatMap((row) =>
      row.kind === "tool"
        ? [[row.entry.item.key, row.entry.approval]]
        : row.kind === "tools"
          ? row.entries.flatMap((entry) => (entry.kind === "tool" ? [[entry.entry.item.key, entry.entry.approval]] : []))
          : []
    )
  );
}

describe("chatRows", () => {
  const items = buildTimeline(events);

  it("marks_the_tool_whose_call_awaits_approval_by_its_tool_use_id", () => {
    expect(approvals(chatRows(items, events, { toolUseIds: new Set(["tool-1"]) }))).toEqual({ "2": "pending", "5": null });
  });

  it("falls_back_to_the_last_unanswered_tool_of_the_turn", () => {
    expect(approvals(chatRows(items, events, { toolUseIds: new Set() }))).toEqual({ "2": null, "5": "pending" });
  });

  it("falls_back_to_the_running_reply_when_a_message_is_queued_below_it", () => {
    const queued = [events[0], event(2, { kind: "Status", status: "Running" }), event(3, { kind: "ToolUse", toolName: "Bash", toolUseId: "tool-3", toolInput: "{}" }), event(4, { kind: "Prompt", text: "Also this" })];

    expect(approvals(chatRows(buildTimeline(queued), queued, { toolUseIds: new Set() }))).toEqual({ "3": "pending" });
  });

  it("marks_nothing_without_a_pending_approval", () => {
    expect(approvals(chatRows(items, events))).toEqual({ "2": null, "5": null });
  });
});
