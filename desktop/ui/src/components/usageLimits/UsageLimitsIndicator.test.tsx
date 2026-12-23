import { act, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { connectFakeHost } from "../../test/fakeHost";
import { displayText } from "../../test/fixtures";
import { limitWindow, limitsSnapshot } from "../../domain/usageLimits/usageLimitFixtures";
import { initialUsageLimitsState, usageLimitsStore } from "../../domain/usageLimits/usageLimitsStore";
import { formatClockTime } from "../../domain/usageLimits/usageLimitFormat";
import { limitsPanelStore } from "../../state/limitsPanel";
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
    await vi.waitFor(() => expect(indicator).toHaveTextContent("5h 85% · W 20%"));
    const meters = [...indicator.querySelectorAll("[data-severity]")].map((meter) => meter.getAttribute("data-severity"));
    expect(meters).toEqual(["warning", "neutral"]);
    expect(screen.getByText("85%")).toHaveClass("text-warn");
    expect(indicator).toHaveAccessibleName(/, Codex limits: /);
  });

  it("marks_stale_data_with_its_observation_time", () => {
    connectFakeHost({});
    usageLimitsStore.set({
      ...initialUsageLimitsState,
      loaded: true,
      agents: [limitsSnapshot({ state: "Stale", fetchedAt: "2026-12-07T09:40:00Z" })]
    });
    render(<UsageLimitsIndicator agentId="claude-code" />);

    expect(screen.getByTestId("usage-limits-indicator")).toHaveTextContent(`5h 36% · W 40%as of ${formatClockTime("2026-12-07T09:40:00Z")}`);
  });

  it("shows_a_current_limit_as_reached", () => {
    connectFakeHost({});
    usageLimitsStore.set({
      ...initialUsageLimitsState,
      loaded: true,
      agents: [limitsSnapshot({ limitReached: true, windows: [limitWindow({ usedPercent: 100, status: "Current", observedAt: "2026-12-07T09:59:00Z" })] })]
    });
    render(<UsageLimitsIndicator agentId="claude-code" />);

    expect(screen.getByText("Limit reached")).toHaveClass("text-warn");
    expect(screen.queryByTestId("usage-limits-freshness")).not.toBeInTheDocument();
  });

  it("shows_a_stale_limit_muted_with_its_observation_time", () => {
    connectFakeHost({});
    usageLimitsStore.set({
      ...initialUsageLimitsState,
      loaded: true,
      agents: [
        limitsSnapshot({
          state: "Stale",
          limitReached: true,
          windows: [limitWindow({ usedPercent: 100, status: "Stale", observedAt: "2026-12-07T09:30:00Z" })]
        })
      ]
    });
    render(<UsageLimitsIndicator agentId="claude-code" />);

    const indicator = screen.getByTestId("usage-limits-indicator");
    expect(indicator).not.toHaveTextContent("Limit reached");
    expect(screen.getByTestId("usage-limits-freshness")).toHaveTextContent(`as of ${formatClockTime("2026-12-07T09:30:00Z")}`);
    expect(indicator.querySelector("[data-status]")).toHaveAttribute("data-severity", "neutral");
    expect(screen.getByText("100%")).toHaveClass("text-muted-foreground");
  });

  it("flips_a_reached_limit_to_reset_when_the_clock_passes_the_reset", () => {
    vi.useFakeTimers({ toFake: ["Date", "setTimeout", "clearTimeout", "setInterval", "clearInterval"] });
    vi.setSystemTime(new Date("2026-12-07T10:00:00Z"));
    connectFakeHost({});
    usageLimitsStore.set({
      ...initialUsageLimitsState,
      loaded: true,
      agents: [
        limitsSnapshot({
          limitReached: true,
          windows: [
            limitWindow({ usedPercent: 100, resetsAt: "2026-12-07T10:00:05Z", status: "Current", observedAt: "2026-12-07T09:59:00Z" }),
            limitWindow({ id: "weekly", kind: "Weekly", label: "Weekly", usedPercent: 36, resetsAt: "2026-12-10T08:00:00Z", status: "Current", observedAt: "2026-12-07T09:59:00Z" })
          ]
        })
      ]
    });
    render(<UsageLimitsIndicator agentId="claude-code" />);
    const indicator = screen.getByTestId("usage-limits-indicator");
    expect(indicator).toHaveTextContent("Limit reached5h 100% · W 36%");

    act(() => vi.advanceTimersByTime(5_000));

    expect(indicator).toHaveTextContent("5h 0% · W 36%Reset, refreshing…");
    expect(indicator).not.toHaveTextContent("Limit reached");
  });

  it("shows_not_available_without_data", async () => {
    connectFakeHost({ "GET /api/usage-limits": { status: 503, body: { title: "Host unavailable" } } });
    render(<UsageLimitsIndicator agentId="claude-code" />);

    const indicator = screen.getByTestId("usage-limits-indicator");
    expect(indicator).toHaveTextContent("Limits n/a");
    expect(indicator).toHaveAccessibleName("Limits n/a, Claude limits not available. Open limits");
  });

  it("shows_not_available_when_the_provider_has_no_windows", () => {
    connectFakeHost({});
    usageLimitsStore.set({
      ...initialUsageLimitsState,
      loaded: true,
      agents: [limitsSnapshot({ state: "SignedOut", windows: [], message: displayText("Sign in to Claude.") })]
    });
    render(<UsageLimitsIndicator agentId="claude-code" />);

    expect(screen.getByTestId("usage-limits-indicator")).toHaveTextContent("Limits n/a");
  });

  it("click_should_open_the_details_at_the_indicator_without_leaving_the_page", async () => {
    connectFakeHost({});
    window.location.hash = "#/tasks";
    usageLimitsStore.set({ ...initialUsageLimitsState, loaded: true, agents: [claude] });
    render(<UsageLimitsIndicator agentId="claude-code" />);

    await userEvent.click(screen.getByTestId("usage-limits-indicator"));

    expect(await screen.findByRole("dialog", { name: /Claude/ })).toBeVisible();
    expect(limitsPanelStore.get()).toBe(false);
    expect(window.location.hash).toBe("#/tasks");
  });
});
