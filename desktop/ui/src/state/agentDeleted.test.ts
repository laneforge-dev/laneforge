import { afterEach, describe, expect, it } from "vitest";
import type { PendingInput } from "../api/types/pendingInputs";
import { ServerEventTypes } from "../api/types/serverEvents";
import { event, session } from "../test/fixtures";
import { inputDraftKey, readDraft, sessionDraftKey, writeDraft } from "../domain/drafts/drafts";
import { pendingInputsStore } from "../domain/pendingInputs/pendingInputs";
import { handleServerEvent } from "../app/serverEvents/handleServerEvent";
import { agentEventsStore, agentHistoryStore, agentsStore } from "./stores";

describe("agent.deleted", () => {
  afterEach(() => {
    agentsStore.set({});
    agentEventsStore.set({});
    agentHistoryStore.set({});
    pendingInputsStore.set([]);
  });

  it("forgets_the_run_its_events_and_its_inputs", () => {
    agentsStore.set({ gone: session({ id: "gone" }), kept: session({ id: "kept" }) });
    agentEventsStore.set({ gone: [event(1, { sessionId: "gone" })] });
    agentHistoryStore.set({ gone: { hasOlder: true } });
    pendingInputsStore.set([{ id: "input-1", sessionId: "gone", kind: "Approval", status: "Open", createdAt: "2026-11-23T10:00:00Z" } as PendingInput]);

    handleServerEvent({ id: null, type: ServerEventTypes.agentDeleted, data: JSON.stringify({ sessionId: "gone", laneId: "lane-1" }) });

    expect(Object.keys(agentsStore.get())).toEqual(["kept"]);
    expect(agentEventsStore.get()).toEqual({});
    expect(agentHistoryStore.get()).toEqual({});
    expect(pendingInputsStore.get()).toEqual([]);
  });

  it("removes_the_chat_draft_and_the_input_drafts_of_that_session_only", () => {
    agentsStore.set({ gone: session({ id: "gone" }), kept: session({ id: "kept" }) });
    pendingInputsStore.set([{ id: "input-1", sessionId: "gone", kind: "Plan", status: "Open", createdAt: "2026-11-23T10:00:00Z" } as PendingInput]);
    writeDraft(sessionDraftKey("gone"), "chat");
    writeDraft(inputDraftKey("input-1"), "notes");
    writeDraft(sessionDraftKey("kept"), "still here");

    handleServerEvent({ id: null, type: ServerEventTypes.agentDeleted, data: JSON.stringify({ sessionId: "gone", laneId: "lane-1" }) });

    expect([sessionDraftKey("gone"), inputDraftKey("input-1"), sessionDraftKey("kept")].map(readDraft)).toEqual(["", "", "still here"]);
  });
});
