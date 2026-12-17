import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it } from "vitest";
import { connectFakeHost } from "../../test/fakeHost";
import { costSummary } from "../costs/costFixtures";
import { costsStore } from "../costs/costsStore";
import { BudgetSettings } from "./BudgetSettings";
import { parseBudget } from "./BudgetRow";

describe("BudgetSettings", () => {
  beforeEach(() => costsStore.set({ period: "week", agent: "all", summary: null, loading: false, error: null }));

  it("parseBudget_should_accept_amounts_and_empty", () => {
    expect(parseBudget("")).toBeNull();
    expect(parseBudget("$12.5")).toBe(12.5);
    expect(parseBudget("0")).toBe("invalid");
    expect(parseBudget("abc")).toBe("invalid");
  });

  it("blur_should_save_changed_budget", async () => {
    const fetcher = connectFakeHost({
      "GET /api/costs": { body: costSummary({ budgetSettings: { ...costSummary().budgetSettings, dailyUsd: 5 } }) },
      "PUT /api/costs/budgets": (init) => ({ body: JSON.parse(String(init?.body)) })
    });
    render(<BudgetSettings />);
    const daily = screen.getByLabelText("Daily budget");
    await screen.findByDisplayValue("5");

    await userEvent.clear(screen.getByLabelText("Budget per agent"));
    await userEvent.type(screen.getByLabelText("Budget per agent"), "2.5");
    await userEvent.click(daily);

    const put = fetcher.mock.calls.find(([, init]) => (init as RequestInit | undefined)?.method === "PUT");
    expect(JSON.parse(String(put?.[1]?.body))).toEqual({ ...costSummary().budgetSettings, dailyUsd: 5, perAgentUsd: 2.5 });
  });

  it("blur_should_show_error_and_not_save_when_amount_is_invalid", async () => {
    const fetcher = connectFakeHost({ "GET /api/costs": { body: costSummary() } });
    render(<BudgetSettings />);

    await userEvent.type(screen.getByLabelText("Weekly budget"), "-3");
    await userEvent.tab();

    expect(screen.getByRole("alert")).toHaveTextContent("Enter an amount in USD above 0");
    expect(fetcher.mock.calls.some(([, init]) => (init as RequestInit | undefined)?.method === "PUT")).toBe(false);
  });

  it("action_should_save_the_choice_for_one_budget", async () => {
    const fetcher = connectFakeHost({
      "GET /api/costs": { body: costSummary() },
      "PUT /api/costs/budgets": (init) => ({ body: JSON.parse(String(init?.body)) })
    });
    render(<BudgetSettings />);

    await userEvent.selectOptions(screen.getByLabelText("Weekly budget: at the limit"), "Block");

    const put = fetcher.mock.calls.find(([, init]) => (init as RequestInit | undefined)?.method === "PUT");
    expect(JSON.parse(String(put?.[1]?.body))).toEqual({ ...costSummary().budgetSettings, weeklyAtLimit: "Block" });
    expect(screen.getByLabelText("Budget per agent: at the limit")).toHaveValue("Stop");
  });
});
