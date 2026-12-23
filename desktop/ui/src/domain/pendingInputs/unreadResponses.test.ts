import { describe, expect, it } from "vitest";
import { session } from "../../test/fixtures";
import { hasUnreadResponse, isNewUnreadResponse, unreadResponses } from "./unreadResponses";

describe("unread responses", () => {
  it("hasUnreadResponse_should_compare_latest_and_reviewed_sequence", () => {
    expect(hasUnreadResponse(session())).toBe(false);
    expect(hasUnreadResponse(session({ lastResponseSequence: 5 }))).toBe(true);
    expect(hasUnreadResponse(session({ lastResponseSequence: 5, reviewedSequence: 5 }))).toBe(false);
    expect(hasUnreadResponse(session({ lastResponseSequence: 8, reviewedSequence: 5 }))).toBe(true);
  });

  it("unreadResponses_should_skip_read_and_archived_sessions_and_order_oldest_first", () => {
    const agents = {
      newer: session({ id: "newer", lastResponseSequence: 3, updatedAt: "2026-11-23T11:00:00Z" }),
      older: session({ id: "older", lastResponseSequence: 3, updatedAt: "2026-11-23T10:00:00Z" }),
      read: session({ id: "read", lastResponseSequence: 3, reviewedSequence: 3 }),
      archived: session({ id: "archived", lastResponseSequence: 3, archivedAt: "2026-11-23T12:00:00Z" })
    };

    expect(unreadResponses(agents).map(({ id }) => id)).toEqual(["older", "newer"]);
  });

  it("isNewUnreadResponse_should_only_fire_for_a_live_newer_response", () => {
    const before = session({ lastResponseSequence: 3, reviewedSequence: 3 });

    expect(isNewUnreadResponse(before, session({ lastResponseSequence: 6, reviewedSequence: 3 }))).toBe(true);
    expect(isNewUnreadResponse(undefined, session({ lastResponseSequence: 6 }))).toBe(false);
    expect(isNewUnreadResponse(before, session({ lastResponseSequence: 3, reviewedSequence: 3, revision: 4 }))).toBe(false);
    expect(isNewUnreadResponse(session({ lastResponseSequence: 6 }), session({ lastResponseSequence: 6, reviewedSequence: 6 }))).toBe(false);
  });
});
