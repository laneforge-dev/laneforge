import { describe, expect, it } from "vitest";
import { SseParser } from "./sseParser";

describe("SseParser", () => {
  it("feed_should_return_events_when_chunks_split_lines_and_events", () => {
    const parser = new SseParser();

    const first = parser.feed("event: rea");
    const second = parser.feed("dy\ndata: {\"a\":1}\n\nevent: radar.updated\ndata: line1\ndata: line2\n");
    const third = parser.feed("\n: comment\n\n");

    expect(first).toEqual([]);
    expect(second).toEqual([{ type: "ready", data: "{\"a\":1}" }]);
    expect(third).toEqual([{ type: "radar.updated", data: "line1\nline2" }]);
  });

  it("feed_should_default_to_message_type_when_event_field_is_missing", () => {
    expect(new SseParser().feed("data: x\r\n\r\n")).toEqual([{ type: "message", data: "x" }]);
  });
});
