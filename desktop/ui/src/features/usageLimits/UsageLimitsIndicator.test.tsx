import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { connectFakeHost } from "../../test/fakeHost";
import { displayText } from "../../test/fixtures";
import { limitWindow, limitsSnapshot } from "./usageLimitFixtures";
import { initialUsageLimitsState, usageLimitsStore } from "./usageLimitsStore";
import { UsageLimitsIndicator } from "./UsageLimitsIndicator";

const claude = limitsSnapshot();
const codex = limitsSnapshot({
  agentId: "codex",
  windows: [
    limitWindow({ label: "5-hour window", usedPercent: 85 }),
    limitWindow({ id: "weekly", kind: "Weekly", label: "Weekly", usedPercent: 20 })
  ]
});

describe("UsageLimitsIndicator", () => {
  beforeEach(() => {
    vi.useFakeTimers({ toFake: ["Date"] });
    vi.setSystemTime(new Date("2026-12-07T10:00:00Z"));
    usageLimitsStore.set(initialUsageLimitsState);
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it("shows_only_the_provider_of_the_session", async () => {
    connectFakeHost({ "GET /api/usage-limits": { body: { agents: [claude, codex] } } });
    render(<UsageLimitsIndicator agentId="codex" />);

    const indicator = await screen.findByTestId("usage-limits-indicator");
    await vi.waitFor(() => expect(indicator).toHaveTextContent("5h85%Week20%"));
    const meters = [...indicator.querySelectorAll("[data-severity]")].map((meter) => meter.getAttribute("data-severity"));
    expect(meters).toEqual(["warning", "neutral"]);
    expect(screen.getByText("85%")).toHaveClass("text-warn");
    expect(indicator).toHaveAccessibleName(/^Codex limits: /);
  });

  it("marks_stale_data_with_its_age", () => {
    connectFakeHost({});
    usageLimitsStore.set({
      ...initialUsageLimitsState,
      loaded: true,
      agents: [limitsSnapshot({ state: "Stale", fetchedAt: "2026-12-07T09:40:00Z" })]
    });
    render(<UsageLimitsIndicator agentId="claude-code" />);

    expect(screen.getByTestId("usage-limits-indicator")).toHaveTextContent("5h36%Week40%20m ago");
  });

  it("shows_not_available_without_data", async () => {
    connectFakeHost({ "GET /api/usage-limits": { status: 503, body: { title: "Host unavailable" } } });
    render(<UsageLimitsIndicator agentId="claude-code" />);

    const indicator = screen.getByTestId("usage-limits-indicator");
    expect(indicator).toHaveTextContent("Limits n/a");
    expect(indicator).toHaveAccessibleName("Claude Code limits not available. Open limits");
  });

  it("shows_not_available_when_the_provider_has_no_windows", () => {
    connectFakeHost({});
    usageLimitsStore.set({
      ...initialUsageLimitsState,
      loaded: true,
      agents: [limitsSnapshot({ state: "SignedOut", windows: [], message: displayText("Sign in to Claude Code.") })]
    });
    render(<UsageLimitsIndicator agentId="claude-code" />);

    expect(screen.getByTestId("usage-limits-indicator")).toHaveTextContent("Limits n/a");
  });

  it("click_should_open_the_limits_view", async () => {
    connectFakeHost({});
    usageLimitsStore.set({ ...initialUsageLimitsState, loaded: true, agents: [claude] });
    render(<UsageLimitsIndicator agentId="claude-code" />);

    await userEvent.click(screen.getByTestId("usage-limits-indicator"));

    expect(window.location.hash).toBe("#/limits");
  });
});
