import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it } from "vitest";
import { connectFakeHost } from "../../test/fakeHost";
import { costSummary } from "../costs/costFixtures";
import { costsStore } from "../costs/costsStore";
import { BudgetSettings } from "./BudgetSettings";
import { parseBudget } from "./BudgetRow";

describe("BudgetSettings", () => {
  beforeEach(() => costsStore.set({ period: "week", vendor: "all", summary: null, loading: false, error: null }));

  it("parseBudget_should_accept_amounts_and_empty", () => {
    expect(parseBudget("")).toBeNull();
    expect(parseBudget("$12.5")).toBe(12.5);
    expect(parseBudget("0")).toBe("invalid");
    expect(parseBudget("abc")).toBe("invalid");
  });

  it("blur_should_save_changed_budget", async () => {
    const fetcher = connectFakeHost({
      "GET /api/costs": { body: costSummary({ budgetSettings: { dailyUsd: 5, weeklyUsd: null, monthlyUsd: null, perAgentUsd: null } }) },
      "PUT /api/costs/budgets": (init) => ({ body: JSON.parse(String(init?.body)) })
    });
    render(<BudgetSettings />);
    const daily = screen.getByLabelText("Daily budget");
    await screen.findByDisplayValue("5");

    await userEvent.clear(screen.getByLabelText("Budget per agent"));
    await userEvent.type(screen.getByLabelText("Budget per agent"), "2.5");
    await userEvent.click(daily);

    const put = fetcher.mock.calls.find(([, init]) => (init as RequestInit | undefined)?.method === "PUT");
    expect(JSON.parse(String(put?.[1]?.body))).toEqual({ dailyUsd: 5, weeklyUsd: null, monthlyUsd: null, perAgentUsd: 2.5 });
  });

  it("blur_should_show_error_and_not_save_when_amount_is_invalid", async () => {
    const fetcher = connectFakeHost({ "GET /api/costs": { body: costSummary() } });
    render(<BudgetSettings />);

    await userEvent.type(screen.getByLabelText("Weekly budget"), "-3");
    await userEvent.tab();

    expect(screen.getByRole("alert")).toHaveTextContent("Enter an amount in USD above 0");
    expect(fetcher.mock.calls.some(([, init]) => (init as RequestInit | undefined)?.method === "PUT")).toBe(false);
  });
});
