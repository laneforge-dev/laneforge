import { afterEach, describe, expect, it } from "vitest";
import type { PendingInput } from "../api/types/pendingInputs";
import { ServerEventTypes } from "../api/types/serverEvents";
import { event, session } from "../test/fixtures";
import { pendingInputsStore } from "./pendingInputs";
import { handleServerEvent } from "./serverEventBridge";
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
});
