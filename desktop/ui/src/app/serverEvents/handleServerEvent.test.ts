import { afterEach, describe, expect, it } from "vitest";
import { connectFakeHost } from "../../test/fakeHost";
import { repository, session, snapshot } from "../../test/fixtures";
import { handleServerEvent } from "./handleServerEvent";
import { agentsStore, radarStore, repositoriesStore } from "../../state/stores";

function requestedPaths(fetcher: ReturnType<typeof connectFakeHost>): string[] {
  return fetcher.mock.calls.map(([url]) => new URL(String(url)).pathname);
}

describe("handleServerEvent", () => {
  afterEach(() => {
    repositoriesStore.set([]);
    radarStore.set({});
    agentsStore.set({});
  });

  it("message_updated_should_add_a_queued_message_and_remove_it_once_delivered", () => {
    agentsStore.set({ "session-1": session({ id: "session-1", queuedMessages: [] }) });
    const queued = { id: "message-1", text: "Run the tests", createdAt: "2026-12-01T00:00:00Z", updatedAt: "2026-12-01T00:00:00Z", state: "Queued" };

    handleServerEvent({ id: "20", type: "agent.message-updated", data: JSON.stringify({ sessionId: "session-1", laneId: "lane-1", message: queued }) });
    expect(agentsStore.get()["session-1"]?.queuedMessages.map((message) => message.id)).toEqual(["message-1"]);

    handleServerEvent({ id: "21", type: "agent.message-updated", data: JSON.stringify({ sessionId: "session-1", laneId: "lane-1", message: { ...queued, state: "Delivered", updatedAt: "2026-12-01T00:00:05Z" } }) });
    expect(agentsStore.get()["session-1"]?.queuedMessages).toEqual([]);
  });

  it("repository_added_should_show_the_repository_and_load_its_radar", async () => {
    const added = repository({ id: "repo-new", name: "storefront", path: "/code/storefront" });
    repositoriesStore.set([repository({ id: "repo-1", name: "api" })]);
    connectFakeHost({ "GET /api/repos/repo-new/radar": { body: snapshot({ repositoryId: "repo-new" }) } });

    handleServerEvent({ id: "10", type: "repository.added", data: JSON.stringify({ repository: added }) });

    expect(repositoriesStore.get().map((item) => item.id)).toEqual(["repo-1", "repo-new"]);
    await expect.poll(() => radarStore.get()["repo-new"]?.repositoryId).toBe("repo-new");
  });

  it("radar_of_an_unknown_repository_should_reload_the_repositories", async () => {
    const added = repository({ id: "repo-new", name: "storefront", path: "/code/storefront" });
    connectFakeHost({
      "GET /api/repos": { body: [added] },
      "GET /api/repos/repo-new/radar": { body: snapshot({ repositoryId: "repo-new" }) }
    });

    handleServerEvent({ id: "11", type: "radar.updated", data: JSON.stringify({ repositoryId: "repo-new", snapshot: snapshot({ repositoryId: "repo-new" }) }) });

    await expect.poll(() => repositoriesStore.get().map((item) => item.id)).toEqual(["repo-new"]);
  });

  it("resync_should_reload_sessions_repositories_and_pending_inputs", async () => {
    const fetcher = connectFakeHost({ "GET /api/agents": { body: { sessions: [], next: null } } });

    handleServerEvent({ id: "9", type: "resync", data: "{}" });

    await expect.poll(() => requestedPaths(fetcher)).toEqual(expect.arrayContaining(["/api/agents", "/api/repos", "/api/pending-inputs"]));
  });

  it("ready_should_reload_only_when_the_server_could_not_resume_after_a_reconnect", async () => {
    const first = connectFakeHost({});
    handleServerEvent({ id: null, type: "ready", data: JSON.stringify({ serverTime: "2026-12-01T00:00:00Z", resumed: false }) });
    await new Promise((resolve) => setTimeout(resolve, 0));
    expect(requestedPaths(first)).toEqual([]);
    const resumed = connectFakeHost({});

    handleServerEvent({ id: null, type: "ready", data: JSON.stringify({ serverTime: "2026-12-01T00:00:01Z", resumed: true }) });
    await new Promise((resolve) => setTimeout(resolve, 0));
    expect(requestedPaths(resumed)).toEqual([]);

    const fresh = connectFakeHost({ "GET /api/agents": { body: { sessions: [], next: null } } });
    handleServerEvent({ id: null, type: "ready", data: JSON.stringify({ serverTime: "2026-12-01T00:00:02Z", resumed: false }) });
    await expect.poll(() => requestedPaths(fresh)).toContain("/api/agents");
  });
});
