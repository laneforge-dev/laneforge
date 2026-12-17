import { describe, expect, it } from "vitest";
import { handleServerEvent } from "../../state/serverEventBridge";
import { connectFakeHost } from "../../test/fakeHost";
import { catalogAgent, codexAgent, displayText } from "../../test/fixtures";
import { agentCatalogStore, agentEntry, agentLabel, agentShortLabel, checkAgent } from "./agentCatalogStore";

describe("agentCatalogStore", () => {
  it("labels_should_come_from_the_catalog_and_fall_back_to_the_id", () => {
    expect(agentLabel("claude-code")).toBe("Claude Code");
    expect(agentShortLabel("claude-code")).toBe("Claude");
    expect(agentLabel("gemini")).toBe("gemini");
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
});
