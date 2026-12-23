import { beforeEach, describe, expect, it, vi } from "vitest";
import type { ApiClient } from "../api/apiClient";
import type { AgentSession } from "../api/types/agents";
import type { RadarSnapshot } from "../api/types/radar";
import { ServerEventTypes } from "../api/types/serverEvents";
import { laneDraftKey, readDraft, sessionDraftKey, writeDraft } from "../domain/drafts/drafts";
import { lane, session, snapshot } from "../test/fixtures";
import { createLane, deleteLane, forgetRepository, refreshAgents, refreshRadar } from "./actions";
import { handleServerEvent } from "../app/serverEvents/handleServerEvent";
import * as stores from "./stores";

function deferred<T>() {
  let resolve!: (value: T) => void;
  const promise = new Promise<T>((done) => {
    resolve = done;
  });
  return { promise, resolve };
}

function radar(baseCommit: string): RadarSnapshot {
  return { repositoryId: "repo-1", baseBranch: "main", baseCommit, lanes: [], overlaps: [], error: null, analyzedAt: "2026-12-17T10:00:00Z" } as unknown as RadarSnapshot;
}

function useClient(client: Partial<ApiClient>): void {
  vi.spyOn(stores, "requireClient").mockReturnValue(client as ApiClient);
}

describe("a refresh that answers after a newer server event", () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    stores.agentsStore.set({});
    stores.radarStore.set({});
  });

  it("does not bring a deleted chat back", async () => {
    const page = deferred<{ sessions: AgentSession[]; next: null }>();
    useClient({ getAgents: () => page.promise } as unknown as Partial<ApiClient>);
    const kept = session({ id: "kept", revision: 1 });
    const gone = session({ id: "gone", revision: 2, deletionPending: true });
    stores.agentsStore.set({ kept, gone });

    const refresh = refreshAgents();
    handleServerEvent({ id: "1", type: ServerEventTypes.agentDeleted, data: JSON.stringify({ sessionId: "gone" }) });
    page.resolve({ sessions: [kept, gone], next: null });
    await refresh;

    expect(Object.keys(stores.agentsStore.get())).toEqual(["kept"]);
  });

  it("still loads a chat that comes back later", async () => {
    const gone = session({ id: "gone", revision: 2 });
    handleServerEvent({ id: "1", type: ServerEventTypes.agentDeleted, data: JSON.stringify({ sessionId: "gone" }) });
    useClient({ getAgents: async () => ({ sessions: [gone], next: null }) } as unknown as Partial<ApiClient>);

    await refreshAgents();

    expect(Object.keys(stores.agentsStore.get())).toEqual(["gone"]);
  });

  it("drops the draft of a chat that was deleted while the app was closed", async () => {
    writeDraft(sessionDraftKey("gone"), "old text");
    writeDraft(sessionDraftKey("kept"), "still here");
    useClient({ getAgents: async () => ({ sessions: [session({ id: "kept" })], next: null }) } as unknown as Partial<ApiClient>);

    await refreshAgents();

    expect([sessionDraftKey("gone"), sessionDraftKey("kept")].map(readDraft)).toEqual(["", "still here"]);
  });

  it("keeps the draft of a chat that was started during the refresh", async () => {
    const page = deferred<{ sessions: AgentSession[]; next: null }>();
    useClient({ getAgents: () => page.promise } as unknown as Partial<ApiClient>);

    const refresh = refreshAgents();
    writeDraft(sessionDraftKey("new"), "typed during the start");
    page.resolve({ sessions: [], next: null });
    await refresh;

    expect(readDraft(sessionDraftKey("new"))).toBe("typed during the start");
  });

  it.each([
    ["with", true, ""],
    ["without", false, "start text"]
  ])("handles the start draft of a lane that is deleted %s its worktree", async (_, removeWorktree, draft) => {
    writeDraft(laneDraftKey("lane-1"), "start text");
    writeDraft(laneDraftKey("lane-2"), "other lane");
    useClient({
      deleteLane: async () => ({ deletionId: "deletion-1", status: "Waiting" }),
      getRadar: async () => radar("base"),
      getAgents: async () => ({ sessions: [], next: null })
    } as unknown as Partial<ApiClient>);

    await deleteLane("repo-1", "lane-1", { mode: "WhenIdle", removeWorktree, removeAgentFiles: false });

    expect([laneDraftKey("lane-1"), laneDraftKey("lane-2")].map(readDraft)).toEqual([draft, "other lane"]);
  });

  it("drops the start drafts of a removed repository", () => {
    stores.radarStore.set({ "repo-1": snapshot({ repositoryId: "repo-1", lanes: [lane({ id: "lane-1", repositoryId: "repo-1" })] }) });
    writeDraft(laneDraftKey("lane-1"), "start text");
    writeDraft(laneDraftKey("lane-2"), "other repository");

    forgetRepository("repo-1");

    expect([laneDraftKey("lane-1"), laneDraftKey("lane-2")].map(readDraft)).toEqual(["", "other repository"]);
  });

  it("does not replace newer lanes with older ones", async () => {
    const answer = deferred<RadarSnapshot>();
    useClient({ getRadar: () => answer.promise });

    const refresh = refreshRadar("repo-1");
    handleServerEvent({ id: "1", type: ServerEventTypes.radarUpdated, data: JSON.stringify({ repositoryId: "repo-1", snapshot: radar("new") }) });
    answer.resolve(radar("old"));
    await refresh;

    expect(stores.radarStore.get()["repo-1"].baseCommit).toBe("new");
  });

  it("keeps a created lane until the host lists it", async () => {
    const created = lane({ id: "created", repositoryId: "repo-1", name: "Created" });
    const before = snapshot({ repositoryId: "repo-1", lanes: [] });
    const listed = { ...created, name: "Listed" };
    const receive = (next: RadarSnapshot) =>
      handleServerEvent({ id: "1", type: ServerEventTypes.radarUpdated, data: JSON.stringify({ repositoryId: "repo-1", snapshot: next }) });
    const shownNames = () => stores.radarStore.get()["repo-1"].lanes.map((shown) => shown.name);
    useClient({ createLane: async () => created, getRadar: async () => before });
    await createLane("repo-1", { name: "Created" });

    receive(before);
    expect(shownNames()).toEqual(["Created"]);

    receive({ ...before, lanes: [listed] });
    expect(shownNames()).toEqual(["Listed"]);

    receive(before);
    expect(shownNames()).toEqual([]);
  });
});
