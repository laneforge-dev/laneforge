import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { inputDraftKey, keepOnlyDrafts, laneDraftKey, moveDraft, readDraft, sessionDraftKey, writeDraft } from "./drafts";

async function restartApp() {
  vi.resetModules();
  return import("./drafts");
}

describe("drafts", () => {
  beforeEach(() => window.localStorage.clear());
  afterEach(() => vi.restoreAllMocks());

  it("a_draft_should_survive_an_app_restart", async () => {
    writeDraft(sessionDraftKey("one"), "Half a thought\nsecond line");
    writeDraft(laneDraftKey("one"), "Start here");

    const restarted = await restartApp();

    expect(restarted.readDraft(sessionDraftKey("one"))).toBe("Half a thought\nsecond line");
    expect(restarted.readDraft(laneDraftKey("one"))).toBe("Start here");
  });

  it("an_emptied_draft_should_leave_nothing_in_storage", async () => {
    writeDraft(sessionDraftKey("one"), "Text");
    writeDraft(sessionDraftKey("one"), "");

    expect(window.localStorage).toHaveLength(0);
    expect((await restartApp()).readDraft(sessionDraftKey("one"))).toBe("");
  });

  it("session_lane_and_input_drafts_with_the_same_id_should_not_collide", () => {
    writeDraft(sessionDraftKey("same"), "chat");
    writeDraft(laneDraftKey("same"), "lane");
    writeDraft(inputDraftKey("same"), "notes");

    expect([sessionDraftKey("same"), laneDraftKey("same"), inputDraftKey("same")].map(readDraft)).toEqual(["chat", "lane", "notes"]);
  });

  it("keeping_known_sessions_should_only_drop_drafts_of_unknown_sessions", () => {
    writeDraft(sessionDraftKey("known"), "stay");
    writeDraft(sessionDraftKey("gone"), "drop");
    writeDraft(laneDraftKey("gone"), "other scope");

    keepOnlyDrafts("session", ["known"]);

    expect([sessionDraftKey("known"), sessionDraftKey("gone"), laneDraftKey("gone")].map(readDraft)).toEqual(["stay", "", "other scope"]);
  });

  it("a_moved_draft_should_stand_before_the_text_that_is_already_there", () => {
    writeDraft(laneDraftKey("one"), "typed first, ");
    writeDraft(sessionDraftKey("new"), "typed second");

    moveDraft(laneDraftKey("one"), sessionDraftKey("new"));

    expect([laneDraftKey("one"), sessionDraftKey("new")].map(readDraft)).toEqual(["", "typed first, typed second"]);
  });

  it("typing_should_still_work_when_storage_is_full", () => {
    vi.spyOn(Storage.prototype, "setItem").mockImplementation(() => {
      throw new DOMException("full", "QuotaExceededError");
    });

    writeDraft(sessionDraftKey("one"), "Text");

    expect(readDraft(sessionDraftKey("one"))).toBe("Text");
  });
});
