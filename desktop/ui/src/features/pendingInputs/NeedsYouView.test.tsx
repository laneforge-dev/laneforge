import { act, fireEvent, render, screen, within } from "@testing-library/react";
import { beforeEach, describe, expect, it } from "vitest";
import { App } from "../../app/App";
import { handleServerEvent } from "../../state/serverEventBridge";
import { connectFakeHost } from "../../test/fakeHost";
import { event, lane, session, snapshot } from "../../test/fixtures";
import { agentsStore, radarStore, repositoriesStore } from "../../state/stores";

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
  laneId: "lane-1",
  action: "RunCommand",
  workingDirectory: null,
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
  laneId: "lane-1",
  action: "RunCommand",
  workingDirectory: null,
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
  act(() => handleServerEvent({ id: null, type: "pending-input.updated", data: JSON.stringify({ laneId: "lane-1", input }) }));
}

describe("Needs you", () => {
  beforeEach(() => {
    window.location.hash = "#/needs-you";
    repositoriesStore.set([{ id: "repo-1", name: "repo", path: "/code/repo", baseBranch: "main", mainLaneId: "main-repo-1", registeredAt: "" }]);
    radarStore.set({ "repo-1": snapshot({ repositoryId: "repo-1", lanes: [lane()] }) });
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
      "POST /api/pending-inputs/approval-1/answer": { status: 409, body: { title: "Already answered", errorCode: "PendingInput.Resolved" } },
      "GET /api/pending-inputs": { body: [] }
    });

    render(<App />);
    publish(approval);
    fireEvent.click(screen.getByRole("button", { name: "Allow once" }));

    expect(await screen.findByRole("heading", { name: "You’re all caught up" })).toBeInTheDocument();
  });

  it("lists unread responses next to requests, filters them and clears them when marked as read", async () => {
    const unread = session({ lastResponseSequence: 7, reviewedSequence: 3, revision: 1 });
    agentsStore.set({ "agent-1": unread });
    const requests = connectFakeHost({
      "GET /api/agents/agent-1/events": { body: [event(7, { text: "All tests pass now.", createdAt: "2026-11-23T10:04:00Z" })] },
      "POST /api/agents/agent-1/read": { body: { ...unread, reviewedSequence: 7, revision: 2 } }
    });

    render(<App />);
    publish(approval);

    expect(screen.getByRole("button", { name: /Needs you\s*2\s*waiting/ })).toBeInTheDocument();
    const responses = screen.getByRole("list", { name: "Responses in login" });
    expect(within(responses).getByText("Response ready")).toBeInTheDocument();
    expect(await within(responses).findByText("All tests pass now.")).toBeInTheDocument();
    expect(within(responses).getByRole("link", { name: "Open response" })).toHaveAttribute("href", "#/sessions/agent-1?event=7");

    fireEvent.click(screen.getByRole("radio", { name: "Replies" }));
    expect(screen.queryByRole("list", { name: "Requests in login" })).not.toBeInTheDocument();
    expect(screen.getByRole("list", { name: "Responses in login" })).toBeInTheDocument();

    fireEvent.click(screen.getByRole("radio", { name: "Requests" }));
    expect(screen.queryByRole("list", { name: "Responses in login" })).not.toBeInTheDocument();

    fireEvent.click(screen.getByRole("radio", { name: "All" }));
    fireEvent.click(screen.getByRole("button", { name: "Mark as read" }));

    expect(await screen.findByRole("button", { name: /Needs you\s*1\s*waiting/ })).toBeInTheDocument();
    expect(screen.queryByRole("list", { name: "Responses in login" })).not.toBeInTheDocument();
    expect(requests).toHaveBeenCalledWith(expect.stringContaining("/api/agents/agent-1/read"), expect.objectContaining({ method: "POST" }));
  });

  it("groups items by lane and leaves out sessions outside registered repositories", () => {
    connectFakeHost({ "GET /api/agents/agent-1/events": { body: [] } });
    agentsStore.set({
      "agent-1": session({ lastResponseSequence: 7, reviewedSequence: 3 }),
      "agent-2": session({ id: "agent-2", cwd: "/elsewhere", repositoryId: "repo-gone", laneId: "lane-gone" })
    });

    render(<App />);
    publish(approval);
    publish({ ...question, sessionId: "agent-2" });

    const group = screen.getByRole("region", { name: "Lane login" });
    expect(within(group).getByRole("link", { name: "login" })).toHaveAttribute("href", "#/repositories/repo-1/lanes/lane-1");
    expect(group).toHaveTextContent("repo · waits for approval");
    expect(within(group).getByRole("heading", { name: "Run a command" })).toBeInTheDocument();
    expect(within(group).getByRole("list", { name: "Responses in login" })).toBeInTheDocument();
    expect(screen.queryByRole("heading", { name: "Choose the checks" })).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: /Needs you\s*2\s*waiting/ })).toBeInTheDocument();
  });

  it("shows a newer response again after an older one was read", () => {
    connectFakeHost({ "GET /api/agents/agent-1/events": { body: [] } });
    agentsStore.set({ "agent-1": session({ lastResponseSequence: 4, reviewedSequence: 4, revision: 1 }) });

    render(<App />);
    expect(screen.queryByRole("list", { name: "Responses in login" })).not.toBeInTheDocument();

    act(() => handleServerEvent({
      id: null,
      type: "agent.updated",
      data: JSON.stringify({ sessionId: "agent-1", session: session({ lastResponseSequence: 9, reviewedSequence: 4, revision: 2 }) })
    }));

    expect(screen.getByRole("list", { name: "Responses in login" })).toBeInTheDocument();
  });
});
