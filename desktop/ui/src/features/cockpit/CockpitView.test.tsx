import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it } from "vitest";
import type { PendingInput } from "../../api/types/pendingInputs";
import { pendingInputsStore } from "../../state/pendingInputs";
import { agentEventsStore, agentsStore, repositoriesStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { event, session } from "../../test/fixtures";
import { CockpitView } from "./CockpitView";

const repository = { id: "repo-1", name: "api", path: "/code/api", baseBranch: "main", registeredAt: "2026-11-01T00:00:00Z" };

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
    agentsStore.set({
      "agent-1": session({ id: "agent-1", title: "OAuth refresh", cwd: "/code/api", status: "Idle" }),
      "agent-2": session({ id: "agent-2", title: "Startup latency", cwd: "/code/api", status: "Running" }),
      "agent-3": session({ id: "agent-3", title: "Old work", cwd: "/code/api", status: "Stopped" })
    });
    pendingInputsStore.set([approval("agent-1")]);
    agentEventsStore.set({});
    connectFakeHost({
      "GET /api/agents/agent-1/events": { body: [event(1, { sessionId: "agent-1", kind: "Text", text: "The fix is ready." })] },
      "GET /api/agents/agent-2/events": { body: [] },
      "POST /api/agents/agent-2/messages": (init) => {
        sent.push(JSON.parse(String(init?.body)));
        return { body: session({ id: "agent-2", title: "Startup latency", cwd: "/code/api", status: "Running" }) };
      },
      "POST /api/pending-inputs/input-1/answer": { body: { ...approval("agent-1"), status: "Answered" } }
    });
  });

  afterEach(() => {
    agentsStore.set({});
    repositoriesStore.set([]);
    pendingInputsStore.set([]);
  });

  it("shows_active_sessions_grouped_by_repository_with_waiting_first", async () => {
    render(<CockpitView />);

    expect(screen.getByText("2 active · 1 waiting")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /api/, expanded: true })).toBeInTheDocument();
    expect(screen.queryByText("Old work")).not.toBeInTheDocument();
    const titles = screen.getAllByRole("heading", { level: 3 }).map((heading) => heading.textContent);
    expect(titles).toEqual(["OAuth refresh", "Startup latency"]);
    expect(await screen.findByText("The fix is ready.")).toBeInTheDocument();
  });

  it("answers_an_approval_inline", async () => {
    render(<CockpitView />);

    const card = screen.getAllByRole("article").find((article) => within(article).queryByText("OAuth refresh"))!;
    expect(within(card).getByText("dotnet test --filter OAuth")).toBeInTheDocument();
    fireEvent.click(within(card).getByRole("button", { name: "Allow once" }));

    await waitFor(() => expect(pendingInputsStore.get()).toHaveLength(0));
  });

  it("sends_a_message_from_the_card_composer", async () => {
    render(<CockpitView />);

    const input = screen.getByLabelText("Message Startup latency");
    fireEvent.change(input, { target: { value: "Keep going" } });
    fireEvent.keyDown(input, { key: "Enter" });

    await waitFor(() => expect(sent).toEqual([{ prompt: "Keep going" }]));
  });

  it("lists_resumable_managed_sessions_and_stretches_cards_per_row", () => {
    agentsStore.set({
      "agent-1": session({ id: "agent-1", title: "OAuth refresh", cwd: "/code/api", status: "Idle" }),
      "agent-4": session({ id: "agent-4", title: "Taken over", cwd: "/code/api", status: "Resumable" })
    });

    render(<CockpitView />);

    expect(screen.getByRole("heading", { name: "Taken over" })).toBeInTheDocument();
    const grid = screen.getAllByRole("article")[0].parentElement;
    expect(grid).toHaveClass("grid-cols-2");
    expect(grid).not.toHaveClass("items-start");
  });

  it("jumps_to_a_session_with_command_number", async () => {
    render(<CockpitView />);

    fireEvent.keyDown(window, { key: "2", metaKey: true });

    await waitFor(() => expect(screen.getByLabelText("Message Startup latency")).toHaveFocus());
  });
});
