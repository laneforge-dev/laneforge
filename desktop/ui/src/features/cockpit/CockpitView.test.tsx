import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it } from "vitest";
import type { PendingInput } from "../../api/types/pendingInputs";
import { pendingInputsStore } from "../../state/pendingInputs";
import { agentEventsStore, agentsStore, radarStore, repositoriesStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { changedFile, event, lane, session, snapshot } from "../../test/fixtures";
import { CockpitView } from "./CockpitView";

const repository = { id: "repo-1", name: "api", path: "/code/api", baseBranch: "main", mainLaneId: "main-repo-1", registeredAt: "2026-11-01T00:00:00Z" };

function approval(sessionId: string): PendingInput {
  return {
    id: "input-1",
    sessionId,
    kind: "Approval",
    source: "Managed",
    status: "Open",
    title: "Run integration tests?",
    detail: null,
    reason: null,
    toolName: "Bash",
    toolUseId: null,
    toolInput: JSON.stringify({ command: "dotnet test --filter OAuth" }),
    questions: [],
    laneId: "lane-1",
    action: "RunCommand",
    workingDirectory: null,
    canAllowForSession: false,
    isSubagent: false,
    createdAt: new Date().toISOString(),
    resolvedAt: null,
    decision: null
  };
}

describe("CockpitView", () => {
  let sent: unknown[] = [];

  beforeEach(() => {
    sent = [];
    window.localStorage.clear();
    repositoriesStore.set([repository]);
    radarStore.set({
      "repo-1": snapshot({
        repositoryId: "repo-1",
        lanes: [
          lane({ id: "lane-oauth", name: "oauth", branch: "lf/oauth", worktreePath: "/lanes/api/oauth", changedFiles: [changedFile("src/auth.ts"), changedFile("src/token.ts")] }),
          lane({ id: "lane-latency", name: "latency", branch: "lf/latency", worktreePath: "/lanes/api/latency" }),
          lane({ id: "lane-old", name: "old", branch: "lf/old", worktreePath: "/lanes/api/old" }),
          lane({ id: "lane-ready", name: "ready", branch: "lf/ready", worktreePath: "/lanes/api/ready" }),
          lane({ id: "lane-empty", name: "empty", branch: "lf/empty", worktreePath: "/lanes/api/empty" })
        ]
      })
    });
    agentsStore.set({
      "agent-1": session({ id: "agent-1", title: "OAuth refresh", cwd: "/lanes/api/oauth", laneId: "lane-oauth", status: "Idle" }),
      "agent-2": session({ id: "agent-2", title: "Startup latency", cwd: "/lanes/api/latency", laneId: "lane-latency", status: "Running" }),
      "agent-3": session({ id: "agent-3", title: "Old work", cwd: "/lanes/api/old", laneId: "lane-old", status: "Stopped" }),
      "agent-5": session({ id: "agent-5", title: "Ready", cwd: "/lanes/api/ready", laneId: "lane-ready", status: "Idle", reviewedSequence: 9, lastResponseSequence: 9 }),
      "agent-4": session({ id: "agent-4", title: "Elsewhere", cwd: "/elsewhere", repositoryId: "repo-gone", laneId: "lane-gone", status: "Running" })
    });
    pendingInputsStore.set([approval("agent-1")]);
    agentEventsStore.set({});
    connectFakeHost({
      "GET /api/agents/agent-1/events": { body: [event(1, { sessionId: "agent-1", kind: "Text", text: "The fix is ready." })] },
      "GET /api/agents/agent-2/events": { body: [] },
      "GET /api/agents/agent-5/events": { body: [] },
      "POST /api/agents/agent-2/messages": (init) => {
        sent.push(JSON.parse(String(init?.body)));
        return { body: session({ id: "agent-2", title: "Startup latency", cwd: "/lanes/api/latency", laneId: "lane-latency", status: "Running" }) };
      },
      "POST /api/pending-inputs/input-1/answer": { body: { ...approval("agent-1"), status: "Answered" } }
    });
  });

  afterEach(() => {
    agentsStore.set({});
    repositoriesStore.set([]);
    radarStore.set({});
    pendingInputsStore.set([]);
  });

  it("shows_one_card_per_active_lane_with_waiting_first", async () => {
    render(<CockpitView />);

    expect(screen.getByText("3 active lanes · 1 waiting")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /api\s*3 lanes/, expanded: true })).toBeInTheDocument();
    const titles = screen.getAllByRole("heading", { level: 3 }).map((heading) => heading.textContent);
    expect(titles).toEqual(["oauth", "latency", "ready"]);
    expect(screen.queryByText("old")).not.toBeInTheDocument();
    expect(screen.queryByText("empty")).not.toBeInTheDocument();
    expect(screen.queryByText("Elsewhere")).not.toBeInTheDocument();
    const card = screen.getByRole("article", { name: "Lane oauth" });
    expect(card).toHaveTextContent("api · lf/oauth · 2 changed files");
    expect(card).toHaveTextContent("Waiting for approval");
    expect(await within(card).findByText("The fix is ready.")).toBeInTheDocument();
    expect(screen.getByText("One lane is waiting.")).toBeInTheDocument();
  });

  it("opens_the_lane_view_from_the_card_title", () => {
    render(<CockpitView />);

    fireEvent.click(screen.getByRole("button", { name: "latency" }));

    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-latency");
  });

  it("answers_an_approval_inline", async () => {
    render(<CockpitView />);

    const card = screen.getByRole("article", { name: "Lane oauth" });
    expect(within(card).getByText("dotnet test --filter OAuth")).toBeInTheDocument();
    fireEvent.click(within(card).getByRole("button", { name: "Allow once" }));

    await waitFor(() => expect(pendingInputsStore.get()).toHaveLength(0));
  });

  it("sends_a_message_to_the_lane_run", async () => {
    render(<CockpitView />);

    const input = screen.getByLabelText("Message latency");
    fireEvent.change(input, { target: { value: "Keep going" } });
    fireEvent.keyDown(input, { key: "Enter" });

    await waitFor(() => expect(sent).toEqual([{ prompt: "Keep going" }]));
  });

  it("lists_resumable_managed_lanes_and_stretches_cards_per_row", () => {
    agentsStore.set({
      "agent-1": session({ id: "agent-1", title: "OAuth refresh", cwd: "/lanes/api/oauth", laneId: "lane-oauth", status: "Idle" }),
      "agent-4": session({ id: "agent-4", title: "Taken over", cwd: "/lanes/api/ready", laneId: "lane-ready", status: "Resumable" })
    });

    render(<CockpitView />);

    expect(screen.getByRole("heading", { name: "ready" })).toBeInTheDocument();
    const grid = screen.getAllByRole("article")[0].parentElement;
    expect(grid).toHaveClass("grid-cols-2");
    expect(grid).not.toHaveClass("items-start");
  });

  it("jumps_to_a_lane_with_command_number", async () => {
    render(<CockpitView />);

    fireEvent.keyDown(window, { key: "2", metaKey: true });

    await waitFor(() => expect(screen.getByLabelText("Message latency")).toHaveFocus());
  });
});
