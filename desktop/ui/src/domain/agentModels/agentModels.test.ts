import { describe, expect, it } from "vitest";
import { agentModels, catalogAgent, codexAgent, displayText, settings } from "../../test/fixtures";
import { choiceRequest, initialChoice, modelDisplayName, modelName, sessionModelName, supportedEfforts, withModel } from "./agentModels";

const notReady = (agent: ReturnType<typeof catalogAgent>) => ({ ...agent, readiness: { ...agent.readiness, state: "NotReady" as const, message: displayText("Sign in first.") } });

describe("agentModels", () => {
  it.each([
    ["claude-opus-5-5", "Opus 5.5"],
    ["claude-sonnet-5-5-20261001", "Sonnet 5.5"],
    ["claude-haiku-5", "Haiku 5"],
    ["claude-opus-5-5[1m]", "Opus 5.5"],
    ["claude-3-5-sonnet-20241022", "Sonnet 3.5"],
    ["gpt-6-luna", "gpt-6-luna"]
  ])("model_display_name_should_format_%s_as_%s", (id, name) => {
    expect(modelDisplayName(id, [])).toBe(name);
  });

  it("model_display_name_should_prefer_the_catalog_name", () => {
    expect(modelDisplayName("opus", agentModels())).toBe("Opus 5.5");
  });

  it("initial_choice_should_use_the_last_used_agent_model_and_effort", () => {
    const choice = initialChoice([catalogAgent(), codexAgent()], settings({ lastUsed: { agentId: "codex", model: "gpt-6-luna", effort: "high" } }));

    expect(choice).toEqual({ agentId: "codex", model: "gpt-6-luna", effort: "high" });
  });

  it("initial_choice_should_fall_back_to_the_first_ready_agent_when_the_last_used_is_not_ready", () => {
    const choice = initialChoice([catalogAgent(), notReady(codexAgent())], settings({ lastUsed: { agentId: "codex", model: "gpt-6-luna", effort: "high" } }));

    expect(choice).toEqual({ agentId: "claude-code", model: null, effort: null });
  });

  it("initial_choice_should_prefer_the_remembered_pick_of_a_ready_agent", () => {
    const lastUsed = settings({ lastUsed: { agentId: "claude-code", model: "sonnet", effort: null } });

    expect(initialChoice([catalogAgent(), codexAgent()], lastUsed, { agentId: "codex", model: "gpt-6-luna", effort: "max" })).toEqual({ agentId: "codex", model: "gpt-6-luna", effort: "max" });
    expect(initialChoice([catalogAgent(), notReady(codexAgent())], lastUsed, { agentId: "codex", model: "gpt-6-luna", effort: "max" })).toEqual({ agentId: "claude-code", model: "sonnet", effort: null });
  });

  it("initial_choice_should_use_the_first_ready_agent_without_history", () => {
    expect(initialChoice([notReady(catalogAgent()), codexAgent()], settings({ lastUsed: null }))).toEqual({ agentId: "codex", model: null, effort: null });
  });

  it("with_model_should_drop_an_effort_the_new_model_does_not_support", () => {
    const agents = agentModels();

    expect(withModel({ agentId: "claude-code", model: "opus", effort: "max" }, "claude-code", "sonnet", agents)).toEqual({ agentId: "claude-code", model: "sonnet", effort: null });
    expect(withModel({ agentId: "claude-code", model: "opus", effort: "high" }, "codex", "gpt-6-luna", agents)).toEqual({ agentId: "codex", model: "gpt-6-luna", effort: "high" });
    expect(supportedEfforts({ agentId: "claude-code", model: "haiku", effort: null }, agents)).toEqual([]);
  });

  it("names_and_requests_should_treat_null_as_the_agent_default", () => {
    const agents = agentModels();

    expect(modelName({ agentId: "codex", model: null, effort: null }, agents)).toBe("Default");
    expect(modelName({ agentId: "codex", model: "unknown-x", effort: null }, agents)).toBe("unknown-x");
    expect(sessionModelName({ agentId: "claude-code", model: null }, agents)).toBeNull();
    expect(choiceRequest({ agentId: "codex", model: null, effort: null })).toEqual({});
    expect(choiceRequest({ agentId: "codex", model: "gpt-6-luna", effort: "max" })).toEqual({ model: "gpt-6-luna", effort: "max" });
  });
});
