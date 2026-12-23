import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import { connectFakeHost } from "../../test/fakeHost";
import { limitWindow, limitsSnapshot } from "../../domain/usageLimits/usageLimitFixtures";
import { initialUsageLimitsState, usageLimitsStore } from "../../domain/usageLimits/usageLimitsStore";
import { LimitsPanel } from "./LimitsPanel";

function renderPanel() {
  render(
    <TooltipProvider>
      <LimitsPanel />
    </TooltipProvider>
  );
}

const claude = limitsSnapshot({
  plan: "max",
  windows: [
    limitWindow({ usedPercent: 92 }),
    limitWindow({ id: "weekly", kind: "Weekly", label: "Weekly", usedPercent: 40, resetsAt: "2026-12-10T08:00:00Z", windowMinutes: 10080 }),
    limitWindow({ id: "weekly-fable", kind: "WeeklyModel", label: "Weekly · Fable", usedPercent: 12, resetsAt: "2026-12-10T08:00:00Z", windowMinutes: 10080 })
  ]
});

describe("LimitsPanel", () => {
  beforeEach(() => {
    vi.useFakeTimers({ toFake: ["Date"] });
    vi.setSystemTime(new Date("2026-12-07T10:00:00Z"));
    usageLimitsStore.set({ ...initialUsageLimitsState, loaded: true, agents: [claude] });
  });

  afterEach(() => {
    vi.useRealTimers();
    usageLimitsStore.set(initialUsageLimitsState);
  });

  it("shows_every_window_in_one_card_per_agent_with_plan_state_and_severity_only_on_meter_and_percent", () => {
    connectFakeHost({});
    renderPanel();

    const agent = screen.getByRole("region", { name: "Claude" });
    expect(agent).toHaveAttribute("data-testid", "limits-panel-agent-claude-code");
    expect(within(agent).getByText("Max")).toBeInTheDocument();
    expect(within(agent).getByText("Available")).toBeInTheDocument();
    const windows = within(agent).getAllByRole("group");
    expect(windows.map((window) => window.getAttribute("aria-label"))).toEqual(["5-hour window", "Weekly", "Weekly · Fable"]);
    expect(windows[0]).toHaveAttribute("data-severity", "danger");
    expect(windows[0].querySelector(".text-warn")).toHaveTextContent("92% used");
    expect(within(windows[0]).getByText("5-hour window")).not.toHaveClass("text-warn");
    expect(within(windows[0]).getByText(/resets in 2 h 10 min/)).toBeInTheDocument();
    expect(within(agent).getByText("Updated 4 min ago")).toBeInTheDocument();
  });

  it("shows_limit_reached_in_the_card_header", () => {
    usageLimitsStore.set({ ...initialUsageLimitsState, loaded: true, agents: [limitsSnapshot({ limitReached: true, windows: [limitWindow({ usedPercent: 100 })] })] });
    connectFakeHost({});
    renderPanel();

    expect(within(screen.getByRole("region", { name: "Claude" })).getByText("Limit reached")).toBeInTheDocument();
  });

  it("shows_one_card_per_agent_and_no_lane_usage", () => {
    usageLimitsStore.set({ ...initialUsageLimitsState, loaded: true, agents: [claude, limitsSnapshot({ agentId: "codex", plan: "plus" })] });
    const fetcher = connectFakeHost({});
    renderPanel();

    expect(screen.getAllByRole("region").map((region) => region.getAttribute("data-testid"))).toEqual(["limits-panel-agent-claude-code", "limits-panel-agent-codex"]);
    expect(within(screen.getByRole("region", { name: "Codex" })).getByText("Plus")).toBeInTheDocument();
    expect(fetcher.mock.calls.some(([input]) => String(input).includes("/api/costs/lanes"))).toBe(false);
  });

  it("refreshes_only_the_agent_of_the_card", async () => {
    usageLimitsStore.set({ ...initialUsageLimitsState, loaded: true, agents: [claude, limitsSnapshot({ agentId: "codex", plan: "plus" })] });
    const fetcher = connectFakeHost({ "POST /api/usage-limits/refresh": { body: { agents: [claude] } } });
    renderPanel();

    await userEvent.click(within(screen.getByRole("region", { name: "Codex" })).getByRole("button", { name: "Refresh Codex limits" }));

    const refreshes = fetcher.mock.calls.filter(([input, init]) => String(input).includes("/api/usage-limits/refresh") && init?.method === "POST");
    expect(refreshes.map(([input]) => new URL(String(input)).searchParams.get("agentId"))).toEqual(["codex"]);
  });

  it("shows_the_refreshing_state_only_on_the_refreshing_agent", () => {
    usageLimitsStore.set({ ...initialUsageLimitsState, loaded: true, refreshing: ["codex"], agents: [claude, limitsSnapshot({ agentId: "codex", plan: "plus" })] });
    connectFakeHost({});
    renderPanel();

    expect(within(screen.getByRole("region", { name: "Codex" })).getByRole("button", { name: "Refresh Codex limits" })).toHaveAttribute("aria-busy", "true");
    expect(within(screen.getByRole("region", { name: "Claude" })).getByRole("button", { name: "Refresh Claude limits" })).not.toHaveAttribute("aria-busy");
  });

  it("names_an_agent_state_that_is_not_available", () => {
    usageLimitsStore.set({ ...initialUsageLimitsState, loaded: true, agents: [limitsSnapshot({ agentId: "codex", state: "SignedOut", windows: [] })] });
    connectFakeHost({});
    renderPanel();

    expect(within(screen.getByRole("region", { name: "Codex" })).getByText("Signed out")).toBeInTheDocument();
  });
});
