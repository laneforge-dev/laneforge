import { describe, expect, it } from "vitest";
import { ServerEventTypes } from "../../api/types/serverEvents";
import { serverEventHandlers } from "./serverEventHandlers";

describe("serverEventHandlers", () => {
  it.each(Object.values(ServerEventTypes))("%s_has_exactly_one_handler", (type) => {
    expect(serverEventHandlers.filter((handler) => handler.type === type)).toHaveLength(1);
  });
});
