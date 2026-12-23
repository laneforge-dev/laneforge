import { describe, expect, it } from "vitest";
import { session } from "../../test/fixtures";
import { laneStatusLabel } from "./laneModel";
import { sessionState } from "./sessionState";

describe("sessionState", () => {
  it("uses_the_lane_status_vocabulary_for_a_finished_session", () => {
    const state = sessionState(session({ status: "Resumable" }), null);

    expect(state).toEqual({ tone: "idle", label: laneStatusLabel("idle"), pending: null });
    expect(state.label).toBe("Idle");
  });

  it("shows_an_unread_resumable_session_as_response_ready", () => {
    const state = sessionState(session({ status: "Resumable", lastResponseSequence: 4, reviewedSequence: 2 }), null);

    expect(state.label).toBe("Response ready");
  });

  it("shows_a_working_session_as_running", () => {
    expect(sessionState(session({ status: "Running" }), null).label).toBe("Running");
  });
});
