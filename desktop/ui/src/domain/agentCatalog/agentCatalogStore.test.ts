import { describe, expect, it } from "vitest";
import { handleServerEvent } from "../../app/serverEvents/handleServerEvent";
import { connectFakeHost } from "../../test/fakeHost";
import { agentCatalog, catalogAgent, codexAgent, displayText } from "../../test/fixtures";
import { agentCatalogStore, agentEntry, agentLabel, checkAgent, installAgentHooks } from "./agentCatalogStore";

describe("agentCatalogStore", () => {
  it("labels_should_come_from_the_catalog", () => {
    agentCatalogStore.set({ ...agentCatalogStore.get(), catalog: agentCatalog({ agents: [catalogAgent({ displayName: "Claude (catalog)" })] }), loaded: true });

    expect(agentLabel("claude-code")).toBe("Claude (catalog)");
  });

  it("labels_should_use_known_names_before_the_catalog_loads_and_never_the_raw_id", () => {
    expect(agentLabel("claude-code")).toBe("Claude");
    expect(agentLabel("codex")).toBe("Codex");
    expect(agentLabel("gemini")).toBe("Agent");
  });

  it("check_should_replace_the_entry_and_track_the_running_check", async () => {
    const notReady = codexAgent({ readiness: { ...codexAgent().readiness, state: "NotReady", message: displayText("Codex is not signed in.") } });
    connectFakeHost({ "POST /api/agent-catalog/codex/check": { body: notReady } });

    const check = checkAgent("codex");
    expect(agentCatalogStore.get().checking).toEqual(["codex"]);
    await check;

    expect(agentCatalogStore.get().checking).toEqual([]);
    expect(agentEntry("codex")?.readiness.message.text).toBe("Codex is not signed in.");
    expect(agentEntry("claude-code")).toEqual(catalogAgent());
  });

  it("availability_change_should_update_the_agent", () => {
    handleServerEvent({
      id: "3",
      type: "agent.availability-changed",
      data: JSON.stringify({ agent: catalogAgent({ hooks: { status: "Outdated", message: null } }) })
    });

    expect(agentEntry("claude-code")?.hooks.status).toBe("Outdated");
  });

  it("reinstall_should_update_the_agent_from_the_response", async () => {
    const outdated = catalogAgent({ hooks: { status: "Outdated", message: null } });
    handleServerEvent({ id: "4", type: "agent.availability-changed", data: JSON.stringify({ agent: outdated }) });
    const installed = catalogAgent({ readiness: { ...catalogAgent().readiness, checkedAt: "2026-11-23T10:05:00Z" } });
    connectFakeHost({ "POST /api/agent-catalog/claude-code/hooks": { body: installed } });

    await installAgentHooks("claude-code");

    expect(agentEntry("claude-code")?.hooks.status).toBe("Installed");
  });

  it("a_late_older_availability_change_should_not_undo_a_newer_check", () => {
    const newer = catalogAgent({ readiness: { ...catalogAgent().readiness, checkedAt: "2026-11-23T11:00:00Z" } });
    handleServerEvent({ id: "5", type: "agent.availability-changed", data: JSON.stringify({ agent: newer }) });
    const stale = catalogAgent({ hooks: { status: "Outdated", message: null }, readiness: { ...catalogAgent().readiness, checkedAt: "2026-11-23T10:30:00Z" } });

    handleServerEvent({ id: "6", type: "agent.availability-changed", data: JSON.stringify({ agent: stale }) });

    expect(agentEntry("claude-code")?.hooks.status).toBe("Installed");
  });
});
