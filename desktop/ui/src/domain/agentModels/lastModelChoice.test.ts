import { beforeEach, describe, expect, it, vi } from "vitest";
import { forgetModelChoice, lastModelChoice, lastModelChoiceKey, rememberModelChoice, sameChoice } from "./lastModelChoice";

describe("lastModelChoice", () => {
  beforeEach(() => forgetModelChoice());

  it("remember_should_store_the_choice_in_local_storage", () => {
    rememberModelChoice({ agentId: "codex", model: "gpt-6-luna", effort: "high" });

    expect(lastModelChoice()).toEqual({ agentId: "codex", model: "gpt-6-luna", effort: "high" });
    expect(window.localStorage.getItem(lastModelChoiceKey)).toBe('{"agentId":"codex","model":"gpt-6-luna","effort":"high"}');
  });

  it("forget_should_clear_the_stored_choice", () => {
    rememberModelChoice({ agentId: "codex", model: null, effort: null });
    forgetModelChoice();

    expect(lastModelChoice()).toBeNull();
    expect(window.localStorage.getItem(lastModelChoiceKey)).toBeNull();
  });

  it("load_should_ignore_broken_values_and_unknown_efforts", async () => {
    window.localStorage.setItem(lastModelChoiceKey, '{"agentId":"codex","model":"gpt-6-luna","effort":"turbo"}');
    vi.resetModules();
    const fresh = await import("./lastModelChoice");
    expect(fresh.lastModelChoice()).toEqual({ agentId: "codex", model: "gpt-6-luna", effort: null });

    window.localStorage.setItem(lastModelChoiceKey, "not json");
    vi.resetModules();
    expect((await import("./lastModelChoice")).lastModelChoice()).toBeNull();

    window.localStorage.setItem(lastModelChoiceKey, '{"agentId":"","model":null}');
    vi.resetModules();
    expect((await import("./lastModelChoice")).lastModelChoice()).toBeNull();
  });

  it("same_choice_should_compare_agent_model_and_effort", () => {
    expect(sameChoice({ agentId: "codex", model: null, effort: null }, { agentId: "codex", model: null, effort: null })).toBe(true);
    expect(sameChoice({ agentId: "codex", model: null, effort: "low" }, { agentId: "codex", model: null, effort: null })).toBe(false);
  });
});
