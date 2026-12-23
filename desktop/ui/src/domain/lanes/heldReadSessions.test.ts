import { afterEach, describe, expect, it, vi } from "vitest";
import { heldReadSessionsStore, holdReadSession, releaseReadSession } from "./heldReadSessions";

describe("heldReadSessions", () => {
  afterEach(() => {
    vi.restoreAllMocks();
    document.body.innerHTML = "";
    heldReadSessionsStore.set(new Set());
  });

  it("lets_go_as_soon_as_the_chat_is_left", () => {
    holdReadSession("agent-1");
    expect([...heldReadSessionsStore.get()]).toEqual(["agent-1"]);

    releaseReadSession("agent-1");
    expect(heldReadSessionsStore.get().size).toBe(0);
  });

  it("waits_until_the_pointer_has_left_the_lane_list", () => {
    document.body.innerHTML = "<div data-sidebar-row data-flip-key='lane'></div><main></main>";
    const row = document.querySelector("div")!;
    vi.spyOn(document, "querySelector").mockReturnValue(row);
    holdReadSession("agent-1");

    releaseReadSession("agent-1");
    row.dispatchEvent(new MouseEvent("pointermove", { bubbles: true }));
    expect(heldReadSessionsStore.get().has("agent-1")).toBe(true);

    document.body.lastElementChild!.dispatchEvent(new MouseEvent("pointermove", { bubbles: true }));
    expect(heldReadSessionsStore.get().size).toBe(0);
  });
});
