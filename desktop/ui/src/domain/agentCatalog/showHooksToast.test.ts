import { toast } from "sonner";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { agentCatalog, catalogAgent, codexAgent } from "../../test/fixtures";
import { agentSettingsShownStore } from "../settings/settingsNavigation";
import { storeAgentCatalog, storeAgentEntry } from "./agentCatalogStore";
import { hooksToastId } from "./showHooksToast";

const missingCodex = codexAgent({ hooks: { status: "NotInstalled", message: null } });
const outdatedClaude = catalogAgent({ hooks: { status: "Outdated", message: null } });
const later = (agent: typeof missingCodex) => ({ ...agent, readiness: { ...agent.readiness, checkedAt: "2030-01-01T00:00:00Z" } });

const warning = vi.spyOn(toast, "warning");
const dismiss = vi.spyOn(toast, "dismiss");

function lastToast() {
  const call = warning.mock.calls.at(-1);
  return call?.[1] as { description: string; action?: { label: string } } | undefined;
}

describe("showHooksToast", () => {
  beforeEach(() => {
    warning.mockClear();
    dismiss.mockClear();
  });

  afterEach(() => {
    agentSettingsShownStore.set(false);
    toast.dismiss();
  });

  it("a_fixed_agent_should_leave_the_toast_and_the_rest_should_stay", () => {
    storeAgentCatalog(agentCatalog({ agents: [outdatedClaude, missingCodex] }));
    expect(lastToast()?.description).toContain("Codex: plugin not installed.");

    storeAgentEntry(later(codexAgent()));

    expect(lastToast()?.description).not.toContain("Codex");
    expect(lastToast()?.description).toContain("Claude: plugin needs to be reinstalled.");
    expect(dismiss).not.toHaveBeenCalled();
  });

  it("the_toast_should_close_when_no_problem_is_left", () => {
    storeAgentCatalog(agentCatalog({ agents: [catalogAgent(), missingCodex] }));
    warning.mockClear();

    storeAgentEntry(later(codexAgent()));

    expect(dismiss).toHaveBeenCalledWith(hooksToastId);
    expect(warning).not.toHaveBeenCalled();
  });

  it("the_toast_should_not_offer_settings_while_agent_settings_are_shown", () => {
    storeAgentCatalog(agentCatalog({ agents: [catalogAgent(), missingCodex] }));
    expect(lastToast()?.action?.label).toBe("Open settings");

    agentSettingsShownStore.set(true);

    expect(lastToast()?.action).toBeUndefined();
  });
});
