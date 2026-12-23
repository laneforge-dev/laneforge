import { describe, expect, it } from "vitest";
import { catalogAgent } from "../../test/fixtures";
import { agentProblems } from "./agentProblems";

describe("agentProblems", () => {
  it("shows_a_missing_plugin_once_when_the_readiness_check_failed_on_it", () => {
    const agent = catalogAgent({
      readiness: { ...catalogAgent().readiness, state: "NotReady", failedStep: "Hooks", message: { code: "Readiness.HooksMissing", text: "The plugin is missing.", values: {} } },
      hooks: { status: "NotInstalled", message: null }
    });

    expect(agentProblems(agent).map((problem) => problem.id)).toEqual(["hooks"]);
  });

  it("keeps_a_readiness_problem_that_is_not_about_the_plugin", () => {
    const agent = catalogAgent({
      readiness: { ...catalogAgent().readiness, state: "NotReady", failedStep: "SignIn", message: { code: "Readiness.SignedOut", text: "Sign in first.", values: {} } },
      hooks: { status: "NotInstalled", message: null }
    });

    expect(agentProblems(agent).map((problem) => problem.id)).toEqual(["readiness", "hooks"]);
  });
});
