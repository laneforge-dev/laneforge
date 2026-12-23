import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { TurnSummary } from "./TurnSummary";

describe("TurnSummary", () => {
  it("leaves_out_tokens_when_none_were_counted", () => {
    render(<TurnSummary costUsd={0.02} inputTokens={0} outputTokens={0} stopped />);

    expect(screen.getByText(/Stopped/)).toHaveTextContent(/^Stopped · \$0\.02$/);
  });

  it("shows_the_token_count_when_there_is_one", () => {
    render(<TurnSummary costUsd={null} inputTokens={12} outputTokens={30} />);

    expect(document.querySelector("[data-turn-tokens]")).toHaveTextContent("42 tokens");
  });

  it("groups_the_digits_of_a_large_token_count", () => {
    render(<TurnSummary costUsd={null} inputTokens={12000} outputTokens={345} />);

    expect(document.querySelector("[data-turn-tokens]")).toHaveTextContent("12,345 tokens");
  });

  it("names_the_model_that_answered_instead_of_the_chosen_one", () => {
    render(<TurnSummary costUsd={0.36} inputTokens={0} outputTokens={0} substituteModel="claude-sonnet-5-6" />);

    expect(screen.getByText(/Reply finished/)).toHaveTextContent(/^Reply finished · answered by Sonnet 5\.6 · \$0\.36$/);
  });

  it("names_no_model_when_the_chosen_one_answered", () => {
    render(<TurnSummary costUsd={0.02} inputTokens={0} outputTokens={0} />);

    expect(document.querySelector("[data-turn-model]")).toBeNull();
  });

  it("says_that_a_reply_failed", () => {
    render(<TurnSummary costUsd={null} inputTokens={null} outputTokens={null} failed />);

    expect(screen.getByText("Reply failed")).toBeInTheDocument();
  });
});
