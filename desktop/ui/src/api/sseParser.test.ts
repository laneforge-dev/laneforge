import { describe, expect, it } from "vitest";
import { SseParser } from "./sseParser";

describe("SseParser", () => {
  it("feed_should_return_events_when_chunks_split_lines_and_events", () => {
    const parser = new SseParser();

    const first = parser.feed("event: rea");
    const second = parser.feed("dy\ndata: {\"a\":1}\n\nevent: radar.updated\ndata: line1\ndata: line2\n");
    const third = parser.feed("\n: comment\n\n");

    expect(first).toEqual([]);
    expect(second).toEqual([{ id: null, type: "ready", data: "{\"a\":1}" }]);
    expect(third).toEqual([{ id: null, type: "radar.updated", data: "line1\nline2" }]);
  });

  it("feed_should_default_to_message_type_when_event_field_is_missing", () => {
    expect(new SseParser().feed("data: x\r\n\r\n")).toEqual([{ id: null, type: "message", data: "x" }]);
  });

  it("feed_should_carry_the_last_event_id_until_a_new_id_arrives", () => {
    const parser = new SseParser();

    const events = parser.feed("id: 7-1\nevent: agent.event\ndata: a\n\nevent: agent.event\ndata: b\n\nid: 7-3\nevent: resync\ndata: {}\n\n");

    expect(events.map((event) => event.id)).toEqual(["7-1", "7-1", "7-3"]);
  });

  it("feed_should_ignore_heartbeat_comments", () => {
    expect(new SseParser().feed(":\n\n: keep-alive\n\n")).toEqual([]);
  });
});
