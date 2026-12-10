import { describe, expect, it } from "vitest";
import { session } from "../../test/fixtures";
import { sessionState } from "./sessionState";

describe("sessionState", () => {
  it("shows_a_resumable_session_as_ready_to_continue", () => {
    const state = sessionState(session({ status: "Resumable" }), null);

    expect(state).toEqual({ tone: "idle", label: "Ready to continue", pending: null });
  });

  it("shows_an_unread_resumable_session_as_response_ready", () => {
    const state = sessionState(session({ status: "Resumable", lastResponseSequence: 4, reviewedSequence: 2 }), null);

    expect(state.label).toBe("Response ready");
  });
});
