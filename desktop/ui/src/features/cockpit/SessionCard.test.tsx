import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it } from "vitest";
import type { AgentSession } from "../../api/types/agents";
import { useStore } from "../../state/createStore";
import { agentsStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { session } from "../../test/fixtures";
import { SessionCard } from "./SessionCard";

const ROUTE = "POST /api/agents/agent-1/continue";

function bodyOf(init: RequestInit | undefined) {
  return JSON.parse(String(init?.body)) as { terminalClosed: boolean };
}

function StoreCard({ expanded = false }: { expanded?: boolean }) {
  const current = useStore(agentsStore)["agent-1"];
  return current ? (
    <SessionCard
      session={current}
      index={0}
      repositoryName="api"
      pending={undefined}
      events={[]}
      expanded={expanded}
      onToggleExpanded={() => undefined}
      onFocusCard={() => undefined}
      inputRef={() => undefined}
    />
  ) : null;
}

function renderCard(overrides: Partial<AgentSession>, expanded = false) {
  agentsStore.set({ "agent-1": session({ title: "Fix login", ...overrides }) });
  return render(<StoreCard expanded={expanded} />);
}

describe("SessionCard", () => {
  beforeEach(() => {
    agentsStore.set({});
    window.location.hash = "";
  });

  it.each([
    [{ isConnected: true, status: "Running" }, "Connected · running in your terminal"],
    [{ isConnected: false, status: "Running" }, "View only · not connected"],
    [{ isConnected: false, status: "Stopped" }, "Ended in your terminal"]
  ] as const)("shows_take_over_on_every_observed_state %#", (overrides, label) => {
    renderCard({ kind: "Observed", ...overrides });

    expect(screen.getByText(label)).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Continue in Laneforge" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Open session" })).toBeInTheDocument();
  });

  it("hides_take_over_on_managed_cards", () => {
    renderCard({ kind: "Managed", status: "Idle" });

    expect(screen.queryByRole("button", { name: "Continue in Laneforge" })).not.toBeInTheDocument();
    expect(screen.queryByText(/View only/)).not.toBeInTheDocument();
    expect(screen.getByLabelText("Message Fix login")).toBeInTheDocument();
  });

  it("open_session_navigates_to_the_agent_view", () => {
    renderCard({ kind: "Observed", isConnected: true, status: "Running" });

    fireEvent.click(screen.getByRole("button", { name: "Open session" }));

    expect(window.location.hash).toContain("agent-1");
  });

  it("take_over_stays_in_the_cockpit_and_focuses_the_composer", async () => {
    const calls: boolean[] = [];
    connectFakeHost({
      [ROUTE]: (init) => {
        calls.push(bodyOf(init).terminalClosed);
        return { body: session({ title: "Fix login", kind: "Managed", status: "Resumable", revision: 1 }) };
      }
    });
    renderCard({ kind: "Observed", isConnected: true, status: "Running" });

    fireEvent.click(screen.getByRole("button", { name: "Continue in Laneforge" }));

    const input = await screen.findByLabelText("Message Fix login");
    await waitFor(() => expect(input).toHaveFocus());
    expect(calls).toEqual([false]);
    expect(window.location.hash).not.toContain("agent-1");
    expect(screen.queryByRole("button", { name: "Continue in Laneforge" })).not.toBeInTheDocument();
  });

  it("not_connected_running_card_asks_first_and_cancel_keeps_the_writer", async () => {
    const calls: boolean[] = [];
    connectFakeHost({
      [ROUTE]: (init) => {
        calls.push(bodyOf(init).terminalClosed);
        return { body: session({ title: "Fix login", kind: "Managed", status: "Resumable", revision: 1 }) };
      }
    });
    renderCard({ kind: "Observed", isConnected: false, status: "Running" });

    fireEvent.click(screen.getByRole("button", { name: "Continue in Laneforge" }));
    fireEvent.click(await screen.findByRole("button", { name: "Keep current writer" }));
    expect(calls).toEqual([]);
    expect(screen.getByText("View only · not connected")).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Continue in Laneforge" }));
    fireEvent.click(await screen.findByRole("button", { name: "Take ownership" }));

    expect(await screen.findByLabelText("Message Fix login")).toBeInTheDocument();
    expect(calls).toEqual([true]);
  });

  it("does_not_focus_when_the_session_stays_observed", async () => {
    connectFakeHost({ [ROUTE]: { body: session({ title: "Fix login", kind: "Observed", status: "Running", isConnected: true }) } });
    renderCard({ kind: "Observed", isConnected: true, status: "Running" });

    const button = screen.getByRole("button", { name: "Continue in Laneforge" });
    fireEvent.click(button);

    await waitFor(() => expect(button).toBeEnabled());
    expect(screen.queryByRole("textbox")).not.toBeInTheDocument();
  });

  it("collapsed_card_stretches_and_expanded_card_uses_the_clamped_height", () => {
    const { container, unmount } = renderCard({ kind: "Managed", status: "Idle" });
    expect(container.querySelector("article")).toHaveClass("grid-rows-[auto_minmax(0,1fr)]");
    unmount();

    const expanded = renderCard({ kind: "Managed", status: "Idle" }, true);
    expect(expanded.container.querySelector("article")).toHaveClass("h-[clamp(360px,70vh,900px)]");
  });
});
