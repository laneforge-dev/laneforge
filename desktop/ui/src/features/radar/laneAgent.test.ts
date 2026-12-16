import { describe, expect, it } from "vitest";
import { lane, mainLane, session } from "../../test/fixtures";
import { laneAgent } from "./laneAgent";

describe("laneAgent", () => {
  it("laneAgent_should_pick_the_latest_session_of_the_lane", () => {
    const older = session({ id: "older", laneId: "lane-1", updatedAt: "2026-11-23T10:00:00Z" });
    const newer = session({ id: "newer", laneId: "lane-1", updatedAt: "2026-11-23T11:00:00Z" });
    const other = session({ id: "other", laneId: "lane-2", updatedAt: "2026-11-23T12:00:00Z" });

    expect(laneAgent(lane(), [older, other, newer])?.id).toBe("newer");
    expect(laneAgent(lane(), [other])).toBeNull();
  });

  it("laneAgent_should_not_name_an_agent_for_the_main_lane", () => {
    expect(laneAgent(mainLane(), [session({ laneId: "main-1" })])).toBeNull();
  });
});
