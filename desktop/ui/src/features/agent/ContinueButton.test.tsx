import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it } from "vitest";
import { agentsStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { session } from "../../test/fixtures";
import { ContinueButton } from "./ContinueButton";

const ROUTE = "POST /api/agents/agent-1/continue";

function bodyOf(init: RequestInit | undefined) {
  return JSON.parse(String(init?.body)) as { terminalClosed: boolean };
}

describe("ContinueButton", () => {
  beforeEach(() => agentsStore.set({}));

  it("click_should_take_over_directly_when_session_is_stopped", async () => {
    const calls: boolean[] = [];
    connectFakeHost({
      [ROUTE]: (init) => {
        calls.push(bodyOf(init).terminalClosed);
        return { body: session({ kind: "Managed", status: "Stopped" }) };
      }
    });

    render(<ContinueButton session={session({ kind: "Observed", status: "Stopped" })} />);
    fireEvent.click(screen.getByRole("button", { name: "Continue in Laneforge" }));

    await waitFor(() => expect(agentsStore.get()["agent-1"]?.kind).toBe("Managed"));
    expect(calls).toEqual([false]);
    expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument();
  });

  it("click_should_ask_to_close_terminal_when_session_is_running", async () => {
    const calls: boolean[] = [];
    connectFakeHost({
      [ROUTE]: (init) => {
        calls.push(bodyOf(init).terminalClosed);
        return { body: session({ kind: "Managed", status: "Stopped" }) };
      }
    });

    render(<ContinueButton session={session({ kind: "Observed", status: "Running" })} />);
    fireEvent.click(screen.getByRole("button", { name: "Continue in Laneforge" }));
    expect(calls).toEqual([]);
    fireEvent.click(await screen.findByRole("button", { name: "Take ownership" }));

    await waitFor(() => expect(agentsStore.get()["agent-1"]?.kind).toBe("Managed"));
    expect(calls).toEqual([true]);
  });

  it("click_should_ask_to_close_terminal_when_host_reports_active_session", async () => {
    connectFakeHost({
      [ROUTE]: (init) =>
        bodyOf(init).terminalClosed
          ? { body: session({ kind: "Managed", status: "Stopped" }) }
          : { status: 409, body: { title: "Agent session is still active", errorCode: "Agent.SessionActive" } }
    });

    render(<ContinueButton session={session({ kind: "Observed", status: "Stopped" })} />);
    fireEvent.click(screen.getByRole("button", { name: "Continue in Laneforge" }));
    fireEvent.click(await screen.findByRole("button", { name: "Take ownership" }));

    await waitFor(() => expect(agentsStore.get()["agent-1"]?.kind).toBe("Managed"));
  });
});
