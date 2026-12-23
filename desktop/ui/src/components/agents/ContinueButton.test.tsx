import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { AgentSession } from "../../api/types/agents";
import { agentsStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { session } from "../../test/fixtures";
import { ContinueButton } from "./ContinueButton";

const toast = vi.hoisted(() => Object.assign(vi.fn(), { error: vi.fn(), info: vi.fn(), success: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

const ROUTE = "POST /api/agents/agent-1/continue";

function bodyOf(init: RequestInit | undefined) {
  return JSON.parse(String(init?.body)) as { terminalClosed: boolean };
}

describe("ContinueButton", () => {
  beforeEach(() => {
    agentsStore.set({});
    vi.clearAllMocks();
  });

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
    fireEvent.click(await screen.findByRole("button", { name: "Take over" }));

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
    fireEvent.click(await screen.findByRole("button", { name: "Take over" }));

    await waitFor(() => expect(agentsStore.get()["agent-1"]?.kind).toBe("Managed"));
  });

  it("click_should_report_the_updated_session_to_on_continued", async () => {
    const continued: AgentSession[] = [];
    connectFakeHost({ [ROUTE]: { body: session({ kind: "Managed", status: "Resumable" }) } });

    render(<ContinueButton session={session({ kind: "Observed", status: "Stopped" })} onContinued={(updated) => continued.push(updated)} />);
    fireEvent.click(screen.getByRole("button", { name: "Continue in Laneforge" }));

    await waitFor(() => expect(continued.map((updated) => updated.status)).toEqual(["Resumable"]));
    expect(toast.success).not.toHaveBeenCalled();
  });

  it("click_should_inform_when_the_session_stays_observed", async () => {
    connectFakeHost({ [ROUTE]: { body: session({ kind: "Observed", status: "Running", isConnected: true }) } });

    render(<ContinueButton session={session({ kind: "Observed", status: "Running", isConnected: true })} />);
    fireEvent.click(screen.getByRole("button", { name: "Continue in Laneforge" }));

    await waitFor(() => expect(toast.info).toHaveBeenCalledWith("Waiting for Claude to finish its reply in the terminal."));
  });

  it("click_should_show_an_error_and_enable_the_button_again_when_take_over_fails", async () => {
    connectFakeHost({ [ROUTE]: { status: 500, body: { title: "Host exploded", errorCode: "Host.Failure" } } });

    render(<ContinueButton session={session({ kind: "Observed", status: "Stopped" })} />);
    const button = screen.getByRole("button", { name: "Continue in Laneforge" });
    fireEvent.click(button);

    await waitFor(() => expect(toast.error).toHaveBeenCalled());
    expect(button).toBeEnabled();
    expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument();
  });

  it("click_should_disable_the_button_while_the_request_runs", async () => {
    let calls = 0;
    connectFakeHost({
      [ROUTE]: () => {
        calls += 1;
        return { body: session({ kind: "Managed", status: "Resumable" }) };
      }
    });

    render(<ContinueButton session={session({ kind: "Observed", status: "Stopped" })} />);
    const button = screen.getByRole("button", { name: "Continue in Laneforge" });
    fireEvent.click(button);

    expect(screen.getByRole("button", { name: "Continue in Laneforge" })).toHaveAttribute("aria-busy", "true");
    fireEvent.click(screen.getByRole("button", { name: "Continue in Laneforge" }));
    await waitFor(() => expect(screen.getByRole("button", { name: "Continue in Laneforge" })).not.toHaveAttribute("aria-busy"));
    expect(calls).toBe(1);
  });
});
