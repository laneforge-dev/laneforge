import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { connectFakeHost } from "../../test/fakeHost";
import { displayText } from "../../test/fixtures";
import { showUsageLimits } from "./showUsageLimits";
import { limitsSnapshot } from "./usageLimitFixtures";
import { initialUsageLimitsState, usageLimitsStore } from "./usageLimitsStore";

const toast = vi.hoisted(() => Object.assign(vi.fn(), { error: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

describe("showUsageLimits", () => {
  beforeEach(() => {
    vi.useFakeTimers({ toFake: ["Date"] });
    vi.setSystemTime(new Date("2026-12-07T10:00:00Z"));
    usageLimitsStore.set(initialUsageLimitsState);
    toast.mockReset();
    toast.error.mockReset();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it("loads_limits_and_toasts_the_session_provider_summary", async () => {
    connectFakeHost({
      "GET /api/usage-limits": {
        body: { agents: [limitsSnapshot(), limitsSnapshot({ agentId: "codex", state: "SignedOut", windows: [], message: displayText("Run codex login.") })] }
      }
    });

    await showUsageLimits("claude-code");
    await showUsageLimits("codex");

    expect(toast).toHaveBeenNthCalledWith(1, "Claude Code limits: 5h 36% used · Week 40% used · Week resets in 2 d 22 h");
    expect(toast).toHaveBeenNthCalledWith(2, "Run codex login.");
  });

  it("shows_the_load_error", async () => {
    connectFakeHost({ "GET /api/usage-limits": { status: 503, body: { title: "Host unavailable" } } });

    await showUsageLimits("claude-code");

    expect(toast.error).toHaveBeenCalledWith("Host unavailable");
  });
});
