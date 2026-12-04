import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it } from "vitest";
import { pendingInputsStore } from "../../state/pendingInputs";
import { agentsStore, radarStore, repositoriesStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { lane, session, snapshot } from "../../test/fixtures";
import { AgentsView } from "./AgentsView";

const repository = { id: "repo-1", name: "api", path: "/code/api", baseBranch: "main", registeredAt: "2026-11-01T00:00:00Z" };

describe("AgentsView", () => {
  let stopped: string[] = [];

  beforeEach(() => {
    stopped = [];
    window.localStorage.clear();
    repositoriesStore.set([repository]);
    radarStore.set({ "repo-1": snapshot({ lanes: [lane({ id: "lane-1", branch: "lf/login" })] }) });
    pendingInputsStore.set([]);
    agentsStore.set({
      "agent-1": session({ id: "agent-1", title: "Refactor login", cwd: "/code/api", status: "Running", laneId: "lane-1" }),
      "agent-2": session({ id: "agent-2", title: "Fix retries", cwd: "/code/api", status: "Idle", laneId: null, isLive: false }),
      "agent-3": session({ id: "agent-3", title: "Terminal work", kind: "Observed", cwd: "/code/api", status: "Running" })
    });
    connectFakeHost({
      "POST /api/agents/agent-1/stop": () => {
        stopped.push("agent-1");
        return { body: session({ id: "agent-1", status: "Stopped" }) };
      }
    });
  });

  afterEach(() => {
    agentsStore.set({});
    radarStore.set({});
    repositoriesStore.set([]);
  });

  it("lists_managed_sessions_by_repository_with_branch", () => {
    render(<AgentsView />);

    expect(screen.getByRole("radio", { name: "Managed 2" })).toBeChecked();
    expect(screen.getByText("Refactor login")).toBeInTheDocument();
    expect(screen.getByText("lf/login")).toBeInTheDocument();
    expect(screen.queryByText("Terminal work")).not.toBeInTheDocument();
  });

  it("switches_scope_and_searches", () => {
    render(<AgentsView />);

    fireEvent.click(screen.getByRole("radio", { name: "Observed 1" }));
    expect(screen.getByText("Terminal work")).toBeInTheDocument();

    fireEvent.click(screen.getByRole("radio", { name: "Managed 2" }));
    fireEvent.change(screen.getByLabelText("Search sessions"), { target: { value: "retries" } });
    expect(screen.queryByText("Refactor login")).not.toBeInTheDocument();
    expect(screen.getByText("Fix retries")).toBeInTheDocument();
  });

  it("bulk_stops_selected_running_sessions", async () => {
    render(<AgentsView />);

    fireEvent.click(screen.getByLabelText("Select all visible sessions"));
    expect(screen.getByText("2 selected")).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "Stop" }));

    await waitFor(() => expect(stopped).toEqual(["agent-1"]));
    await waitFor(() => expect(screen.queryByText("2 selected")).not.toBeInTheDocument());
  });

  it("opens_row_actions_on_right_click", () => {
    render(<AgentsView />);

    fireEvent.contextMenu(screen.getByText("Fix retries"));

    expect(screen.getByRole("menuitem", { name: "Archive" })).toBeInTheDocument();
  });
});
