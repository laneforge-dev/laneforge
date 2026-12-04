import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { beforeEach, describe, expect, it } from "vitest";
import type { CostSession } from "../../api/types/costs";
import { agentsStore, repositoriesStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { bucket, costSummary } from "./costFixtures";
import { costsStore } from "./costsStore";
import { CostsView } from "./CostsView";

const sessions: CostSession[] = [
  { agentId: "agent-1", title: "Refactor login", repositoryId: "repo-1", vendor: "ClaudeCode", model: "claude-sonnet-5-5", tokens: 1000, costUsd: 3, outcome: "Merged" },
  { agentId: "agent-2", title: "Fix retries", repositoryId: "repo-1", vendor: "Codex", model: "gpt-5.6", tokens: 500, costUsd: 1.5, outcome: "Abandoned" }
];

describe("CostsView", () => {
  beforeEach(() => {
    repositoriesStore.set([{ id: "repo-1", name: "shop", path: "/shop", baseBranch: "main", registeredAt: "" }]);
    agentsStore.set({});
    costsStore.set({ period: "week", vendor: "all", summary: null, loading: false, error: null });
  });

  function connect(requests: URL[] = []) {
    connectFakeHost({
      "GET /api/costs": (_, url) => {
        requests.push(url);
        const vendor = url.searchParams.get("vendor");
        const rows = sessions.filter((row) => !vendor || row.vendor === vendor);
        return {
          body: costSummary({
            totalUsd: rows.reduce((sum, row) => sum + row.costUsd, 0),
            agents: rows.map((row) => bucket({ key: row.agentId, label: row.title, costUsd: row.costUsd, estimatedUsd: 0 })),
            sessions: rows,
            previous: { from: "", to: "", totalUsd: 3, tokens: 0 },
            budgets: [{ period: "Week", limitUsd: 10, spentUsd: 4.5, projectedUsd: 8, state: "Under", periodStart: "", periodEnd: "" }]
          })
        };
      }
    });
  }

  it("shows_key_figures_breakdowns_and_sessions", async () => {
    connect();
    render(<CostsView />);

    const spend = await screen.findByRole("group", { name: "Spend" });
    expect(spend).toHaveTextContent("$4.50");
    expect(spend).toHaveTextContent("↑ 50% vs previous 7 days");
    expect(screen.getByRole("group", { name: "Budget pace" })).toHaveTextContent("45%");
    expect(screen.getByRole("group", { name: "Cost per merged lane" })).toHaveTextContent("$3.00");
    expect(screen.getByRole("group", { name: "Abandoned lanes" })).toHaveTextContent("$1.50");
    expect(within(screen.getByRole("region", { name: "By agent" })).getByText("Claude")).toBeInTheDocument();
    expect(screen.getByText("$0.12 potential savings")).toBeInTheDocument();
    const row = screen.getByRole("button", { name: /Refactor login/ });
    expect(row).toHaveTextContent("claude-sonnet-5-5");
    expect(row).toHaveTextContent("Merged");
  });

  it("filters_by_agent_vendor_on_the_host", async () => {
    const requests: URL[] = [];
    connect(requests);
    render(<CostsView />);
    await screen.findByRole("group", { name: "Spend" });

    fireEvent.click(screen.getByRole("radio", { name: "Codex" }));

    await waitFor(() => expect(screen.getByRole("group", { name: "Spend" })).toHaveTextContent("$1.50"));
    expect(requests.at(-1)?.searchParams.get("vendor")).toBe("Codex");
    expect(screen.queryByRole("button", { name: /Refactor login/ })).not.toBeInTheDocument();
  });

  it("reloads_when_the_period_changes", async () => {
    const requests: URL[] = [];
    connect(requests);
    render(<CostsView />);
    await screen.findByRole("group", { name: "Spend" });

    fireEvent.click(screen.getByRole("radio", { name: "Today" }));

    await waitFor(() => expect(costsStore.get().period).toBe("today"));
    expect(requests.length).toBeGreaterThanOrEqual(2);
  });
});
