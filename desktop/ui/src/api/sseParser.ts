import type { ServerSentEvent } from "./types/serverEvents";

export class SseParser {
  private buffer = "";
  private type = "message";
  private data: string[] = [];
  private lastId: string | null = null;

  feed(chunk: string): ServerSentEvent[] {
    this.buffer += chunk;
    const events: ServerSentEvent[] = [];
    let newline = this.buffer.indexOf("\n");
    while (newline >= 0) {
      const line = this.buffer.slice(0, newline).replace(/\r$/, "");
      this.buffer = this.buffer.slice(newline + 1);
      const event = this.line(line);
      if (event) {
        events.push(event);
      }

      newline = this.buffer.indexOf("\n");
    }

    return events;
  }

  private line(line: string): ServerSentEvent | null {
    if (line === "") {
      if (this.data.length === 0) {
        this.type = "message";
        return null;
      }

      const event = { id: this.lastId, type: this.type, data: this.data.join("\n") };
      this.type = "message";
      this.data = [];
      return event;
    }

    if (line.startsWith(":")) {
      return null;
    }

    const colon = line.indexOf(":");
    const field = colon < 0 ? line : line.slice(0, colon);
    const value = colon < 0 ? "" : line.slice(colon + 1).replace(/^ /, "");
    if (field === "event") {
      this.type = value;
    } else if (field === "data") {
      this.data.push(value);
    } else if (field === "id" && !value.includes("\0")) {
      this.lastId = value;
    }

    return null;
  }
}
