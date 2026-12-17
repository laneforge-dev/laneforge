import { beforeEach, describe, expect, it, vi } from "vitest";
import type { ApiClient } from "../api/apiClient";
import type { AgentSession } from "../api/types/agents";
import type { RadarSnapshot } from "../api/types/radar";
import { ServerEventTypes } from "../api/types/serverEvents";
import { session } from "../test/fixtures";
import { refreshAgents, refreshRadar } from "./actions";
import { handleServerEvent } from "./serverEventBridge";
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

  it("does not replace newer lanes with older ones", async () => {
    const answer = deferred<RadarSnapshot>();
    useClient({ getRadar: () => answer.promise });

    const refresh = refreshRadar("repo-1");
    handleServerEvent({ id: "1", type: ServerEventTypes.radarUpdated, data: JSON.stringify({ repositoryId: "repo-1", snapshot: radar("new") }) });
    answer.resolve(radar("old"));
    await refresh;

    expect(stores.radarStore.get()["repo-1"].baseCommit).toBe("new");
  });
});
