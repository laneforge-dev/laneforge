import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it } from "vitest";
import { costSummary } from "../costs/costFixtures";
import { costsStore } from "../costs/costsStore";
import { connectFakeHost } from "../../test/fakeHost";
import { OptimizationView } from "./OptimizationView";

describe("OptimizationView", () => {
  beforeEach(() => {
    costsStore.set({ period: "week", vendor: "all", summary: null, loading: false, error: null });
    connectFakeHost({ "GET /api/costs": { body: costSummary() } });
  });

  it("shows_potential_savings_cache_rate_and_opportunities", async () => {
    render(<OptimizationView />);

    expect(await screen.findByRole("group", { name: "Potential" })).toHaveTextContent("$0.12");
    expect(screen.getByRole("group", { name: "Cache hit rate" })).toHaveTextContent("60%");
    expect(screen.getByText("Re-reads the same files")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Inspect" })).toBeInTheDocument();
  });

  it("shows_retry_cost_and_applies_a_setting_backed_insight", async () => {
    const applied: string[] = [];
    connectFakeHost({
      "GET /api/costs": {
        body: costSummary({
          retryCostUsd: 0.9,
          oneShotEditRate: 0.82,
          insights: [
            {
              kind: "verboseResponses",
              severity: "Medium",
              agentId: null,
              agentTitle: null,
              title: "Use concise responses",
              detail: "Routine narration costs output tokens.",
              savingsUsd: 1.5,
              measured: false,
              setting: "ConciseResponses"
            }
          ]
        })
      },
      "POST /api/costs/insights/verboseResponses/apply": (_, url) => {
        applied.push(url.pathname);
        return { body: { defaultMode: "acceptEdits", claudePath: null, codexPath: null, conciseResponses: true } };
      }
    });
    render(<OptimizationView />);

    expect(await screen.findByRole("group", { name: "Retry cost" })).toHaveTextContent("$0.90");
    expect(screen.getByRole("group", { name: "One-shot edits" })).toHaveTextContent("82%");
    fireEvent.click(screen.getByRole("button", { name: "Apply" }));

    await waitFor(() => expect(applied).toHaveLength(1));
  });
});
