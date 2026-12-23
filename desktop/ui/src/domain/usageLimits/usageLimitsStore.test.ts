import { beforeEach, describe, expect, it } from "vitest";
import { ServerEventTypes } from "../../api/types/serverEvents";
import { handleServerEvent } from "../../app/serverEvents/handleServerEvent";
import { connectFakeHost } from "../../test/fakeHost";
import { limitsSnapshot } from "./usageLimitFixtures";
import { initialUsageLimitsState, loadUsageLimits, refreshUsageLimits, usageLimitsStore } from "./usageLimitsStore";

const claude = limitsSnapshot();
const codex = limitsSnapshot({ agentId: "codex", plan: "plus" });

describe("usageLimitsStore", () => {
  beforeEach(() => {
    usageLimitsStore.set(initialUsageLimitsState);
  });

  it("load_should_store_both_agents", async () => {
    connectFakeHost({ "GET /api/usage-limits": { body: { agents: [claude, codex] } } });

    await loadUsageLimits();

    expect(usageLimitsStore.get()).toMatchObject({ loaded: true, loading: false, error: null, agents: [claude, codex] });
  });

  it("load_should_keep_an_error_and_allow_a_retry", async () => {
    connectFakeHost({ "GET /api/usage-limits": { status: 503, body: { title: "Host unavailable" } } });

    await loadUsageLimits();

    expect(usageLimitsStore.get()).toMatchObject({ loaded: false, error: "Host unavailable" });
  });

  it("refresh_should_post_the_agent_and_replace_only_its_entry", async () => {
    const refreshed = limitsSnapshot({ agentId: "codex", plan: "pro" });
    const fetcher = connectFakeHost({
      "GET /api/usage-limits": { body: { agents: [claude, codex] } },
      "POST /api/usage-limits/refresh": { body: { agents: [refreshed] } }
    });
    await loadUsageLimits();

    const refreshing = refreshUsageLimits("codex");
    expect(usageLimitsStore.get().refreshing).toEqual(["codex"]);
    await refreshing;

    const url = new URL(String(fetcher.mock.calls.at(-1)?.[0]));
    expect(url.searchParams.get("agentId")).toBe("codex");
    expect(usageLimitsStore.get().agents).toEqual([claude, refreshed]);
    expect(usageLimitsStore.get().refreshing).toEqual([]);
  });

  it("refresh_should_rethrow_failures_and_clear_the_pending_flag", async () => {
    connectFakeHost({ "POST /api/usage-limits/refresh": { status: 500, body: { title: "Refresh failed" } } });

    await expect(refreshUsageLimits("claude-code")).rejects.toThrow("Refresh failed");
    expect(usageLimitsStore.get().refreshing).toEqual([]);
  });

  it("server_event_should_replace_the_agent_snapshot", () => {
    usageLimitsStore.set({ ...initialUsageLimitsState, loaded: true, agents: [claude, codex] });
    const updated = limitsSnapshot({ state: "Stale", message: { code: "UsageLimits.RefreshFailed", text: "Last refresh failed.", values: {} } });

    handleServerEvent({ id: null, type: ServerEventTypes.usageLimitsUpdated, data: JSON.stringify({ snapshot: updated }) });

    expect(usageLimitsStore.get().agents).toEqual([updated, codex]);
  });

  it("load_answering_after_a_newer_server_event_should_keep_the_newer_snapshot", async () => {
    const older = limitsSnapshot({ agentId: "codex", fetchedAt: "2026-12-07T09:56:00Z" });
    const newer = limitsSnapshot({ agentId: "codex", fetchedAt: "2026-12-07T09:57:00Z", windows: [] });
    connectFakeHost({
      "GET /api/usage-limits": () => {
        handleServerEvent({ id: null, type: ServerEventTypes.usageLimitsUpdated, data: JSON.stringify({ snapshot: newer }) });
        return { body: { agents: [older] } };
      }
    });

    await loadUsageLimits();

    expect(usageLimitsStore.get().agents).toEqual([newer]);
  });

  it("server_event_should_keep_catalog_order_when_adding_an_entry", () => {
    usageLimitsStore.set({ ...initialUsageLimitsState, agents: [codex] });

    handleServerEvent({ id: null, type: ServerEventTypes.usageLimitsUpdated, data: JSON.stringify({ snapshot: claude }) });

    expect(usageLimitsStore.get().agents.map((snapshot) => snapshot.agentId)).toEqual(["claude-code", "codex"]);
  });
});
