import { describe, expect, it } from "vitest";
import type { AgentMediaReference } from "../../../api/types/media";
import { event } from "../../../test/fixtures";
import { buildTimeline } from "../../../domain/timeline/buildTimeline";
import { itemKeyForSequence } from "./itemKeyForSequence";

function media(overrides: Partial<AgentMediaReference>): AgentMediaReference {
  return { id: "m1", kind: "Image", sources: ["Tool"], name: "shot.png", mediaType: "image/png", sizeBytes: 10, path: null, caption: null, line: null, ...overrides };
}

describe("timeline media", () => {
  it("buildTimeline_should_collect_media_of_tool_use_and_result_on_the_tool_item", () => {
    const items = buildTimeline([
      event(1, { kind: "ToolUse", toolName: "Read", toolUseId: "t1", media: [media({ id: "a" })] }),
      event(2, { kind: "ToolResult", toolUseId: "t1", media: [media({ id: "b" }), media({ id: "a" })] })
    ]);

    const tool = items[0];
    expect(tool.kind === "tool" && tool.media.map((item) => item.id)).toEqual(["a", "b"]);
  });

  it("buildTimeline_should_keep_media_on_text_and_file_items", () => {
    const items = buildTimeline([
      event(1, { kind: "Text", text: "See /tmp/a.txt", media: [media({ id: "t", kind: "File", sources: ["Mentioned"] })] }),
      event(2, { kind: "FileChange", filePath: "/tmp/out.txt", media: [media({ id: "w", kind: "File", sources: ["Written"] })] })
    ]);

    expect(items.map((item) => ("media" in item ? item.media.map((entry) => entry.id) : null))).toEqual([["t"], ["w"]]);
  });

  it("itemKeyForSequence_should_map_tool_results_and_file_changes_to_their_items", () => {
    const events = [
      event(1, { kind: "ToolUse", toolName: "Read", toolUseId: "t1" }),
      event(2, { kind: "Text", text: "Meanwhile" }),
      event(3, { kind: "ToolResult", toolUseId: "t1" }),
      event(4, { kind: "FileChange", filePath: "/w/a.ts" }),
      event(5, { kind: "FileChange", filePath: "/w/b.ts" })
    ];
    const items = buildTimeline(events);

    expect(itemKeyForSequence(items, events, 3)).toBe("1");
    expect(itemKeyForSequence(items, events, 2)).toBe("2");
    expect(itemKeyForSequence(items, events, 5)).toBe("4");
    expect(itemKeyForSequence(items, events, 99)).toBeNull();
  });
});
