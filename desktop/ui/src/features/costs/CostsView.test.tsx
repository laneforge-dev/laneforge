import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { beforeEach, describe, expect, it } from "vitest";
import type { CostSession } from "../../api/types/costs";
import { agentsStore, radarStore, repositoriesStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { lane, session, snapshot } from "../../test/fixtures";
import { bucket, costSummary } from "./costFixtures";
import { costsStore } from "./costsStore";
import { CostsView } from "./CostsView";

const sessions: CostSession[] = [
  { agentId: "agent-1", title: "Refactor login", repositoryId: "repo-1", agent: "claude-code", model: "claude-sonnet-5-5", tokens: 1000, costUsd: 3, outcome: "Merged" },
  { agentId: "agent-2", title: "Fix retries", repositoryId: "repo-1", agent: "codex", model: "gpt-5.6", tokens: 500, costUsd: 1.5, outcome: "Abandoned" },
  { agentId: "agent-3", title: "Login tests", repositoryId: "repo-1", agent: "claude-code", model: "claude-haiku-5-5", tokens: 200, costUsd: 0.5, outcome: "Open" },
  { agentId: "agent-4", title: "Elsewhere", repositoryId: null, agent: "claude-code", model: "claude-haiku-5-5", tokens: 100, costUsd: 2, outcome: "Open" },
  { agentId: "agent-5", title: "Imported", repositoryId: "repo-1", agent: "claude-code", model: "claude-haiku-5-5", tokens: 100, costUsd: 0, outcome: "Open" }
];

describe("CostsView", () => {
  beforeEach(() => {
    repositoriesStore.set([{ id: "repo-1", name: "shop", path: "/shop", baseBranch: "main", mainLaneId: "main-repo-1", registeredAt: "" }]);
    radarStore.set({
      "repo-1": snapshot({
        repositoryId: "repo-1",
        lanes: [
          lane({ id: "lane-login", name: "login", branch: "lf/login", worktreePath: "/shop-lanes/login" }),
          lane({ id: "lane-retries", name: "retries", branch: "lf/retries", worktreePath: "/shop-lanes/retries" })
        ]
      })
    });
    agentsStore.set({
      "agent-1": session({ id: "agent-1", cwd: "/shop-lanes/login", laneId: "lane-login" }),
      "agent-2": session({ id: "agent-2", cwd: "/shop-lanes/retries", agentId: "codex", laneId: "lane-retries" }),
      "agent-3": session({ id: "agent-3", cwd: "/shop-lanes/login", laneId: "lane-login" }),
      "agent-4": session({ id: "agent-4", cwd: "/elsewhere", repositoryId: "repo-gone", laneId: "lane-gone" }),
      "agent-5": session({ id: "agent-5", cwd: "/shop", laneId: "main-repo-1" })
    });
    costsStore.set({ period: "week", agent: "all", summary: null, loading: false, error: null });
  });

  function connect(requests: URL[] = []) {
    connectFakeHost({
      "GET /api/costs": (_, url) => {
        requests.push(url);
        const agent = url.searchParams.get("agent");
        const rows = sessions.filter((row) => row.repositoryId && (!agent || row.agent === agent));
        return {
          body: costSummary({
            totalUsd: rows.reduce((sum, row) => sum + row.costUsd, 0),
            agents: rows.map((row) => bucket({ key: row.agentId, label: row.title, costUsd: row.costUsd, estimatedUsd: 0 })),
            sessions: rows,
            previous: { from: "", to: "", totalUsd: 3, tokens: 0 },
            budgets: [{ period: "Week", limitUsd: 10, spentUsd: 5, projectedUsd: 8, state: "Under", periodStart: "", periodEnd: "", atLimit: "Warn" }]
          })
        };
      }
    });
  }

  it("keeps_the_spend_of_deleted_lanes_in_one_row_per_repository", async () => {
    connectFakeHost({
      "GET /api/costs": {
        body: costSummary({
          totalUsd: 5,
          sessions: [
            sessions[0],
            { agentId: "gone-1", title: "Old work", repositoryId: "repo-1", agent: "codex", model: "gpt-5.6", tokens: 300, costUsd: 1.25, outcome: "Open", deleted: true },
            { agentId: "gone-2", title: "Older work", repositoryId: "repo-1", agent: "claude-code", model: "claude-haiku-5-5", tokens: 100, costUsd: 0.75, outcome: "Open", deleted: true }
          ]
        })
      }
    });
    render(<CostsView />);

    const deleted = await screen.findByRole("button", { name: /^Deleted lanes/ });
    expect(deleted).toHaveTextContent("2 runs");
    expect(deleted).toHaveTextContent("$2.00");
    expect(deleted).toBeDisabled();
    expect(screen.getByRole("button", { name: /^login/ })).toBeEnabled();
    expect(screen.getByRole("button", { name: /^login/ })).toHaveTextContent("$3.00");
    expect(screen.getByRole("group", { name: "Spend" })).toHaveTextContent("$5.00");
  });

  it("shows_key_figures_breakdowns_and_lanes", async () => {
    connect();
    render(<CostsView />);

    const spend = await screen.findByRole("group", { name: "Spend" });
    expect(spend).toHaveTextContent("$5.00");
    expect(spend).toHaveTextContent("↑ 67% vs previous 7 days");
    expect(screen.getByRole("group", { name: "Budget pace" })).toHaveTextContent("50%");
    expect(screen.getByRole("group", { name: "Cost per merged lane" })).toHaveTextContent("$3.50");
    expect(screen.getByRole("group", { name: "Abandoned lanes" })).toHaveTextContent("$1.50");
    expect(within(screen.getByRole("region", { name: "By agent" })).getByText("Claude")).toBeInTheDocument();
    expect(screen.getByText("$0.12 potential savings")).toBeInTheDocument();
    expect(screen.getByText("All agents · 3 lanes · 1 repository")).toBeInTheDocument();
    const login = screen.getByRole("button", { name: /^login/ });
    expect(login).toHaveTextContent("2 runs");
    expect(login).toHaveTextContent("claude-sonnet-5-5");
    expect(login).toHaveTextContent("$3.50");
    expect(login).toHaveTextContent("Merged");
    expect(screen.getByRole("button", { name: /^retries/ })).toHaveTextContent("Abandoned");
    expect(screen.getByRole("button", { name: /^main/ })).toHaveTextContent("$0.00");
    expect(screen.queryByText("Elsewhere")).not.toBeInTheDocument();
    fireEvent.click(login);
    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-login");
  });

  it("filters_by_agent_on_the_host", async () => {
    const requests: URL[] = [];
    connect(requests);
    render(<CostsView />);
    await screen.findByRole("group", { name: "Spend" });

    fireEvent.click(screen.getByRole("radio", { name: "Codex" }));

    await waitFor(() => expect(screen.getByRole("group", { name: "Spend" })).toHaveTextContent("$1.50"));
    expect(requests.at(-1)?.searchParams.get("agent")).toBe("codex");
    expect(screen.queryByRole("button", { name: /^login/ })).not.toBeInTheDocument();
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
