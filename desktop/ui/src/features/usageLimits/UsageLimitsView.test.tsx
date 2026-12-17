import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { UsageLimitsSnapshot } from "../../api/types/usageLimits";
import { connectFakeHost } from "../../test/fakeHost";
import { displayText } from "../../test/fixtures";
import { limitWindow, limitsSnapshot } from "./usageLimitFixtures";
import { initialUsageLimitsState, usageLimitsStore } from "./usageLimitsStore";
import { UsageLimitsView } from "./UsageLimitsView";

const toast = vi.hoisted(() => Object.assign(vi.fn(), { error: vi.fn(), success: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

function connect(agents: UsageLimitsSnapshot[], refresh?: { status?: number; body?: unknown }) {
  return connectFakeHost({
    "GET /api/usage-limits": { body: { agents } },
    "POST /api/usage-limits/refresh": refresh ?? { body: { agents: [agents[0]] } }
  });
}

async function card(name: string) {
  return screen.findByRole("region", { name });
}

describe("UsageLimitsView", () => {
  beforeEach(() => {
    vi.useFakeTimers({ toFake: ["Date"] });
    vi.setSystemTime(new Date("2026-12-07T10:00:00Z"));
    usageLimitsStore.set(initialUsageLimitsState);
    toast.error.mockReset();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it("shows_a_card_per_agent_with_remaining_limits", async () => {
    connect([limitsSnapshot(), limitsSnapshot({ agentId: "codex", plan: "plus", windows: [limitWindow({ label: "5-hour window" })] })]);
    render(<UsageLimitsView />);

    const claude = await card("Claude Code");
    expect(within(claude).getByText("Available")).toBeInTheDocument();
    const session = within(claude).getByRole("group", { name: "5-hour window" });
    expect(session).toHaveTextContent("36% used");
    expect(session).toHaveTextContent("resets in 2 h 10 min");
    expect(within(session).getByRole("progressbar")).toHaveAttribute("aria-valuenow", "36");
    expect(within(claude).getByRole("group", { name: "Weekly" })).toHaveTextContent("40% used");
    expect(claude).toHaveTextContent("Updated 4 min ago");
    const codex = await card("Codex");
    expect(within(codex).getByText("Plus")).toBeInTheDocument();
    expect(within(codex).getByRole("group", { name: "5-hour window" })).toBeInTheDocument();
  });

  it("shows_stale_windows_with_the_message", async () => {
    connect([limitsSnapshot({ state: "Stale", message: displayText("The last refresh failed. Showing older data.") })]);
    render(<UsageLimitsView />);

    const claude = await card("Claude Code");
    expect(within(claude).getByText("Stale")).toBeInTheDocument();
    expect(within(claude).getByRole("group", { name: "5-hour window" })).toBeInTheDocument();
    expect(claude).toHaveTextContent("The last refresh failed. Showing older data.");
  });

  it.each([
    ["SignedOut", "Signed out", "Sign in to Claude Code to see your limits."],
    ["ApiKey", "API key", "Claude Code uses an API key. Limits are only available for subscriptions."]
  ] as const)("shows_the_fix_hint_for_%s", async (state, label, message) => {
    connect([limitsSnapshot({ state, windows: [], fetchedAt: null, message: displayText(message) })]);
    render(<UsageLimitsView />);

    const claude = await card("Claude Code");
    expect(within(claude).getByText(label)).toBeInTheDocument();
    expect(claude).toHaveTextContent(message);
    expect(claude).toHaveTextContent("Not read yet");
    expect(within(claude).queryByRole("progressbar")).not.toBeInTheDocument();
  });

  it("shows_limit_reached_without_colouring_windows_with_room_left", async () => {
    connect([limitsSnapshot({ limitReached: true })]);
    render(<UsageLimitsView />);

    const claude = await card("Claude Code");
    expect(within(claude).getByRole("status")).toHaveTextContent("Limit reached");
    expect(within(claude).getByRole("group", { name: "5-hour window" })).toHaveAttribute("data-severity", "neutral");
  });

  it("colours_windows_by_used_share", async () => {
    connect([
      limitsSnapshot({
        windows: [limitWindow({ usedPercent: 80 }), limitWindow({ id: "weekly", kind: "Weekly", label: "Weekly", usedPercent: 95 })]
      })
    ]);
    render(<UsageLimitsView />);

    const claude = await card("Claude Code");
    expect(within(claude).getByRole("group", { name: "5-hour window" })).toHaveAttribute("data-severity", "warning");
    expect(within(claude).getByRole("group", { name: "Weekly" })).toHaveAttribute("data-severity", "danger");
  });

  it("shows_credits", async () => {
    connect([limitsSnapshot({ agentId: "codex", credits: { hasCredits: true, unlimited: false, balance: "12.50" } })]);
    render(<UsageLimitsView />);

    expect(await card("Codex")).toHaveTextContent("Credits: 12.50");
  });

  it("refresh_should_post_the_agent", async () => {
    const fetcher = connect([limitsSnapshot()]);
    render(<UsageLimitsView />);
    await card("Claude Code");

    fireEvent.click(screen.getByRole("button", { name: "Refresh Claude Code limits" }));

    await waitFor(() => expect(fetcher.mock.calls.some(([url]) => String(url).endsWith("/refresh?agentId=claude-code"))).toBe(true));
    await waitFor(() => expect(screen.getByRole("button", { name: "Refresh Claude Code limits" })).toBeEnabled());
  });

  it("refresh_failure_should_show_a_toast", async () => {
    connect([limitsSnapshot()], { status: 500, body: { title: "Refresh failed" } });
    render(<UsageLimitsView />);
    await card("Claude Code");

    fireEvent.click(screen.getByRole("button", { name: "Refresh Claude Code limits" }));

    await waitFor(() => expect(toast.error).toHaveBeenCalledWith("Refresh failed"));
  });
});
