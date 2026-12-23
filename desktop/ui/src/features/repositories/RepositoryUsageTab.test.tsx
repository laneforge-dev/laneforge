import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import type { LaneTokens } from "../../api/types/laneTokens";
import { limitsSnapshot } from "../../domain/usageLimits/usageLimitFixtures";
import { initialUsageLimitsState, usageLimitsStore } from "../../domain/usageLimits/usageLimitsStore";
import { connectFakeHost, type FakeResponse } from "../../test/fakeHost";
import { RepositoryUsageTab } from "./RepositoryUsageTab";

function lane(overrides: Partial<LaneTokens> = {}): LaneTokens {
  return {
    laneId: "lane-1",
    repositoryId: "repo-1",
    repositoryName: "api",
    laneName: "Checkout",
    branch: "lf/checkout",
    kind: "Branch",
    removed: false,
    agentId: "claude-code",
    tokens: 100,
    costUsd: null,
    costEstimated: false,
    ...overrides
  };
}

function body(lanes: LaneTokens[]) {
  return { from: "2026-12-07T07:10:00Z", to: "2026-12-07T10:00:00Z", totalTokens: lanes.reduce((sum, entry) => sum + entry.tokens, 0), lanes };
}

function connect(answer: (url: URL) => FakeResponse) {
  return connectFakeHost({ "GET /api/costs/lanes": (_, url) => answer(url) });
}

function renderTab() {
  render(
    <TooltipProvider>
      <RepositoryUsageTab repositoryId="repo-1" />
    </TooltipProvider>
  );
}

function lastQuery(fetcher: ReturnType<typeof connect>): URLSearchParams {
  const calls = fetcher.mock.calls.map((call) => new URL(String(call[0]))).filter((url) => url.pathname === "/api/costs/lanes");
  return calls[calls.length - 1].searchParams;
}

const rows = [
  lane({ laneId: "lane-docs", laneName: "Docs", tokens: 4_100, costUsd: 0.03 }),
  lane({ laneId: "lane-checkout", laneName: "Checkout", tokens: 48_200, costUsd: 0.38 }),
  lane({ laneId: "lane-old", laneName: "Old spike", branch: null, removed: true, agentId: "codex", tokens: 500 })
];

describe("RepositoryUsageTab", () => {
  beforeEach(() => {
    vi.useFakeTimers({ toFake: ["Date"] });
    vi.setSystemTime(new Date("2026-12-07T10:00:00Z"));
    usageLimitsStore.set({ ...initialUsageLimitsState, loaded: true, agents: [limitsSnapshot()] });
    window.location.hash = "#/repositories/repo-1/usage";
  });

  afterEach(() => {
    vi.useRealTimers();
    usageLimitsStore.set(initialUsageLimitsState);
  });

  it("asks_for_this_repository_in_the_current_five_hour_window", async () => {
    const fetcher = connect(() => ({ body: body([]) }));
    renderTab();

    await screen.findByText("No usage in this window yet");
    const query = lastQuery(fetcher);
    expect(query.get("repositoryId")).toBe("repo-1");
    expect(query.get("from")).toBe("2026-12-07T07:10:00.000Z");
    expect(query.has("agent")).toBe(false);
  });

  it("lists_lanes_by_tokens_with_share_cost_and_total", async () => {
    connect(() => ({ body: body(rows) }));
    renderTab();

    const table = await screen.findByRole("table", { name: "Usage by lane" });
    const lines = within(table).getAllByTestId("repository-usage-row");
    expect(lines.map((line) => within(line).getAllByRole("cell").map((cell) => cell.textContent))).toEqual([
      ["Checkout", "Claude", "48.2K", "91%", "$0.38"],
      ["Docs", "Claude", "4.1K", "8%", "$0.03"],
      ["Old spikedeleted", "Codex", "500", "<1%", "—"]
    ]);
    expect(within(lines[0]).getByRole("progressbar", { name: "91% of tokens" })).toBeInTheDocument();
    expect(screen.getByTestId("repository-usage-total")).toHaveTextContent("52.8K tokens · $0.41");
    expect(screen.getByText("Tokens Laneforge recorded in this repository's lanes. Click a lane to open it.")).toBeInTheDocument();
  });

  it("opens_a_live_lane_and_keeps_deleted_lanes_inert", async () => {
    connect(() => ({ body: body(rows) }));
    renderTab();

    await userEvent.click(await screen.findByRole("button", { name: "Checkout" }));
    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-checkout");

    window.location.hash = "#/repositories/repo-1/usage";
    const deleted = screen.getAllByTestId("repository-usage-row")[2];
    expect(deleted).toHaveAttribute("data-removed", "true");
    expect(within(deleted).queryByRole("button")).toBeNull();
    await userEvent.click(deleted);
    expect(window.location.hash).toBe("#/repositories/repo-1/usage");
  });

  it("filters_by_agent_and_range", async () => {
    const fetcher = connect(() => ({ body: body(rows) }));
    renderTab();
    await screen.findByRole("table");

    await userEvent.click(screen.getByRole("combobox", { name: "Agent" }));
    await userEvent.click(await screen.findByRole("option", { name: "Codex" }));
    await vi.waitFor(() => expect(lastQuery(fetcher).get("agent")).toBe("codex"));
    expect(lastQuery(fetcher).get("from")).toBe("2026-12-07T05:00:00.000Z");

    await userEvent.click(screen.getByRole("radio", { name: "30 days" }));
    await vi.waitFor(() => expect(lastQuery(fetcher).get("from")).toBe("2026-11-07T10:00:00.000Z"));

    await userEvent.click(screen.getByRole("combobox", { name: "Agent" }));
    await userEvent.click(await screen.findByRole("option", { name: "Claude" }));
    await userEvent.click(screen.getByRole("radio", { name: "Week" }));
    await vi.waitFor(() => expect(lastQuery(fetcher).get("from")).toBe("2026-12-03T08:00:00.000Z"));
    expect(lastQuery(fetcher).get("agent")).toBe("claude-code");
  });

  it("shows_the_problem_and_retries", async () => {
    let fail = true;
    connect(() => (fail ? { status: 500, body: { title: "Store is busy", code: "Store.Busy" } } : { body: body(rows) }));
    renderTab();

    const alert = await screen.findByRole("alert");
    expect(alert).toHaveTextContent("Usage could not be loaded");
    expect(alert).toHaveTextContent("Store is busy");

    fail = false;
    await userEvent.click(within(alert).getByRole("button", { name: "Try again" }));
    expect(await screen.findByRole("table")).toBeInTheDocument();
    expect(screen.queryByRole("alert")).toBeNull();
  });
});
