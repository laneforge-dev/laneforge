import { act, fireEvent, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it } from "vitest";
import { App } from "../../app/App";
import { handleServerEvent } from "../../state/serverEventBridge";
import { connectFakeHost } from "../../test/fakeHost";
import { session } from "../../test/fixtures";
import { agentsStore } from "../../state/stores";

const approval = {
  id: "approval-1",
  sessionId: "agent-1",
  kind: "Approval",
  source: "Managed",
  status: "Open",
  title: "Run a command",
  detail: "git status",
  reason: null,
  toolName: "Bash",
  toolUseId: "tool-1",
  toolInput: null,
  questions: [],
  canAllowForSession: true,
  isSubagent: true,
  createdAt: "2026-11-23T10:00:00Z",
  resolvedAt: null
};

const question = {
  ...approval,
  id: "question-1",
  kind: "Question",
  title: "Choose the checks",
  detail: null,
  toolName: "AskUserQuestion",
  canAllowForSession: false,
  isSubagent: false,
  questions: [
    {
      question: "Which checks?",
      header: null,
      multiSelect: true,
      options: [{ label: "Build", description: null }, { label: "Tests", description: null }]
    }
  ]
};

function publish(input: object): void {
  act(() => handleServerEvent({ type: "pending-input.updated", data: JSON.stringify(input) }));
}

describe("Needs you", () => {
  beforeEach(() => {
    window.location.hash = "#/needs-you";
    agentsStore.set({ "agent-1": session() });
  });

  it("shows live requests in the sidebar and moves focus to the next card after an answer", async () => {
    const requests = connectFakeHost({
      "POST /api/pending-inputs/approval-1/answer": { body: { ...approval, status: "Answered" } },
      "POST /api/pending-inputs/question-1/answer": { body: { ...question, status: "Answered" } }
    });

    render(<App />);
    publish(approval);
    publish(question);

    expect(screen.getByRole("button", { name: /Needs you\s*2\s*waiting/ })).toHaveAttribute("aria-current", "page");
    expect(screen.getByText("Subagent")).toBeInTheDocument();
    const allow = screen.getByRole("button", { name: "Allow once" });
    allow.focus();
    fireEvent.click(allow);

    expect(await screen.findByRole("button", { name: /Needs you\s*1\s*waiting/ })).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: "Choose the checks" })).toHaveFocus();
    expect(requests).toHaveBeenCalledWith(expect.stringContaining("/approval-1/answer"), expect.objectContaining({
      body: JSON.stringify({ decision: "Allow" })
    }));

    fireEvent.click(screen.getByRole("checkbox", { name: "Build" }));
    fireEvent.click(screen.getByRole("checkbox", { name: "Tests" }));
    fireEvent.click(screen.getByRole("button", { name: "Send answers" }));

    expect(await screen.findByRole("heading", { name: "You’re all caught up" })).toBeInTheDocument();
    expect(requests).toHaveBeenCalledWith(expect.stringContaining("/question-1/answer"), expect.objectContaining({
      body: JSON.stringify({ decision: "Allow", answers: { "Which checks?": "Build, Tests" } })
    }));
  });

  it("refreshes when another client has already answered the request", async () => {
    connectFakeHost({
      "POST /api/pending-inputs/approval-1/answer": { status: 409, body: { title: "Already answered" } },
      "GET /api/pending-inputs": { body: [] }
    });

    render(<App />);
    publish(approval);
    fireEvent.click(screen.getByRole("button", { name: "Allow once" }));

    expect(await screen.findByRole("heading", { name: "You’re all caught up" })).toBeInTheDocument();
  });
});
