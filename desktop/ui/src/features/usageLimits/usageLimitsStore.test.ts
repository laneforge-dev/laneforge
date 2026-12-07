import { beforeEach, describe, expect, it } from "vitest";
import { ServerEventTypes } from "../../api/types/serverEvents";
import { handleServerEvent } from "../../state/serverEventBridge";
import { connectFakeHost } from "../../test/fakeHost";
import { limitsSnapshot } from "./usageLimitFixtures";
import { initialUsageLimitsState, loadUsageLimits, refreshUsageLimits, usageLimitsStore } from "./usageLimitsStore";

const claude = limitsSnapshot();
const codex = limitsSnapshot({ provider: "Codex", plan: "plus" });

describe("usageLimitsStore", () => {
  beforeEach(() => {
    usageLimitsStore.set(initialUsageLimitsState);
  });

  it("load_should_store_both_providers", async () => {
    connectFakeHost({ "GET /api/usage-limits": { body: { providers: [claude, codex] } } });

    await loadUsageLimits();

    expect(usageLimitsStore.get()).toMatchObject({ loaded: true, loading: false, error: null, providers: [claude, codex] });
  });

  it("load_should_keep_an_error_and_allow_a_retry", async () => {
    connectFakeHost({ "GET /api/usage-limits": { status: 503, body: { title: "Host unavailable" } } });

    await loadUsageLimits();

    expect(usageLimitsStore.get()).toMatchObject({ loaded: false, error: "Host unavailable" });
  });

  it("refresh_should_post_the_provider_and_replace_only_its_entry", async () => {
    const refreshed = limitsSnapshot({ provider: "Codex", plan: "pro" });
    const fetcher = connectFakeHost({
      "GET /api/usage-limits": { body: { providers: [claude, codex] } },
      "POST /api/usage-limits/refresh": { body: { providers: [refreshed] } }
    });
    await loadUsageLimits();

    const refreshing = refreshUsageLimits("Codex");
    expect(usageLimitsStore.get().refreshing).toEqual(["Codex"]);
    await refreshing;

    const url = new URL(String(fetcher.mock.calls.at(-1)?.[0]));
    expect(url.searchParams.get("provider")).toBe("Codex");
    expect(usageLimitsStore.get().providers).toEqual([claude, refreshed]);
    expect(usageLimitsStore.get().refreshing).toEqual([]);
  });

  it("refresh_should_rethrow_failures_and_clear_the_pending_flag", async () => {
    connectFakeHost({ "POST /api/usage-limits/refresh": { status: 500, body: { title: "Refresh failed" } } });

    await expect(refreshUsageLimits("ClaudeCode")).rejects.toThrow("Refresh failed");
    expect(usageLimitsStore.get().refreshing).toEqual([]);
  });

  it("server_event_should_replace_the_provider_snapshot", () => {
    usageLimitsStore.set({ ...initialUsageLimitsState, loaded: true, providers: [claude, codex] });
    const updated = limitsSnapshot({ state: "Stale", message: "Last refresh failed." });

    handleServerEvent({ type: ServerEventTypes.usageLimitsUpdated, data: JSON.stringify(updated) });

    expect(usageLimitsStore.get().providers).toEqual([updated, codex]);
  });

  it("server_event_should_keep_provider_order_when_adding_an_entry", () => {
    usageLimitsStore.set({ ...initialUsageLimitsState, providers: [codex] });

    handleServerEvent({ type: ServerEventTypes.usageLimitsUpdated, data: JSON.stringify(claude) });

    expect(usageLimitsStore.get().providers.map((snapshot) => snapshot.provider)).toEqual(["ClaudeCode", "Codex"]);
  });
});
