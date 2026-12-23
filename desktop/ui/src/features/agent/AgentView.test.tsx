import { act, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it } from "vitest";
import { handleServerEvent } from "../../app/serverEvents/handleServerEvent";
import { agentEventsStore, agentsStore, radarStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import type { AgentHookInstallStatus } from "../../api/types/agentCatalog";
import { agentCatalog, catalogAgent, codexAgent, displayText, event, session } from "../../test/fixtures";
import { agentCatalogStore } from "../../domain/agentCatalog/agentCatalogStore";
import { AgentView } from "./AgentView";

function useHooks(claude: AgentHookInstallStatus, codex: AgentHookInstallStatus) {
  agentCatalogStore.set((current) => ({
    ...current,
    catalog: agentCatalog({ agents: [catalogAgent({ hooks: { status: claude, message: null } }), codexAgent({ hooks: { status: codex, message: null } })] })
  }));
}

describe("AgentView", () => {
  beforeEach(() => {
    agentsStore.set({});
    agentEventsStore.set({});
    radarStore.set({});
  });

  it("render_should_offer_prompt_box_and_stop_for_live_managed_agent", async () => {
    const running = session({ status: "Running" });
    connectFakeHost({
      "GET /api/agents/agent-1": { body: running },
      "GET /api/agents/agent-1/events": { body: [event(1, { kind: "Prompt", text: "Hello agent" })] }
    });

    render(<AgentView id="agent-1" />);

    expect(await screen.findByText("Hello agent")).toBeInTheDocument();
    expect(screen.getByLabelText("Message the agent")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "End session" })).toBeInTheDocument();
  });

  it("session_bar_should_start_over_after_clear_and_hide_an_unknown_cost", async () => {
    const usage = { model: null, inputTokens: 1, cachedInputTokens: 0, cacheWriteTokens: 0, outputTokens: 1, reasoningTokens: 0, contextTokens: 6000, contextWindow: 200000, occurredAt: null };
    connectFakeHost({
      "GET /api/agents/agent-1": { body: session({ status: "Idle", title: "Old task", totalCostUsd: null }) },
      "GET /api/agents/agent-1/events": { body: [event(1, { kind: "Prompt", text: "Old task" }), event(2, { kind: "Usage", usage }), event(3, { kind: "Cleared" })] }
    });

    const titles: Array<string | null> = [];
    const slot = document.createElement("div");
    document.body.append(slot);
    render(<AgentView id="agent-1" embedded toolbarSlot={slot} onSessionTitle={(title) => titles.push(title)} />);

    expect(await screen.findByRole("separator", { name: "New session" })).toBeInTheDocument();
    await waitFor(() => expect(titles.at(-1)).toBe("New session"));
    expect(within(slot).getByRole("button", { name: /^Outputs/ })).toBeInTheDocument();
    expect(document.querySelector("[data-context-usage]")).toBeNull();
    expect(document.querySelector("[data-session-cost]")).toBeNull();
  });

  it.each([
    ["End session", /End the session\. Same as \/end in the composer/],
    [/^Outputs/, /Files and images the agent wrote in this session/]
  ])("%s_should_explain_itself_in_a_tooltip", async (name, text) => {
    const running = session({ status: "Running" });
    connectFakeHost({
      "GET /api/agents/agent-1": { body: running },
      "GET /api/agents/agent-1/events": { body: [] }
    });

    render(<AgentView id="agent-1" />);

    await userEvent.hover(await screen.findByRole("button", { name }));

    expect(await screen.findByRole("tooltip")).toHaveTextContent(text);
  });

  it("send_should_be_disabled_with_the_readiness_message_when_the_agent_is_not_ready", async () => {
    agentCatalogStore.set((current) => ({
      ...current,
      catalog: agentCatalog({
        agents: [
          catalogAgent({ readiness: { ...catalogAgent().readiness, state: "NotReady", message: displayText("Claude is not signed in.") } }),
          codexAgent()
        ]
      })
    }));
    connectFakeHost({
      "GET /api/agents/agent-1": { body: session() },
      "GET /api/agents/agent-1/events": { body: [] }
    });

    render(<AgentView id="agent-1" />);
    fireEvent.change(await screen.findByLabelText("Message the agent"), { target: { value: "Go on" } });

    const send = screen.getByRole("button", { name: "Send ↑" });
    expect(send).toBeDisabled();
    expect(screen.getByLabelText(/Claude is not signed in\./)).toBeInTheDocument();
  });

  it("render_should_be_view_only_without_stop_for_observed_agent", async () => {
    const observed = session({ kind: "Observed", status: "Running", isLive: false });
    connectFakeHost({
      "GET /api/agents/agent-1": { body: observed },
      "GET /api/agents/agent-1/events": { body: [] }
    });

    render(<AgentView id="agent-1" />);

    expect(await screen.findByText("Not connected. Laneforge connects when Claude next calls the plugin.")).toBeInTheDocument();
    expect(screen.getByTestId("usage-limits-indicator")).toBeInTheDocument();
    expect(screen.queryByLabelText("Message the agent")).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /Stop/ })).not.toBeInTheDocument();
  });

  it("continue_should_offer_prompt_box_when_observed_session_is_taken_over", async () => {
    const observed = session({ kind: "Observed", status: "Stopped", isLive: false });
    connectFakeHost({
      "GET /api/agents/agent-1": { body: observed },
      "GET /api/agents/agent-1/events": { body: [] },
      "POST /api/agents/agent-1/continue": { body: { ...observed, kind: "Managed", revision: 1 } }
    });

    render(<AgentView id="agent-1" />);
    fireEvent.click(await screen.findByRole("button", { name: "Continue in Laneforge" }));

    expect(await screen.findByLabelText("Message the agent")).toBeInTheDocument();
    expect(screen.queryByText("Session ended in the terminal.")).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Continue in Laneforge" })).not.toBeInTheDocument();
  });

  it("render_should_not_offer_continue_for_managed_agent", async () => {
    connectFakeHost({
      "GET /api/agents/agent-1": { body: session({ status: "Idle" }) },
      "GET /api/agents/agent-1/events": { body: [] }
    });

    render(<AgentView id="agent-1" />);

    expect(await screen.findByLabelText("Message the agent")).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Continue in Laneforge" })).not.toBeInTheDocument();
  });

  it("render_should_drop_working_and_stop_when_agent_updated_idle_event_arrives", async () => {
    connectFakeHost({
      "GET /api/agents/agent-1": { body: session({ status: "Running", revision: 3 }) },
      "GET /api/agents/agent-1/events": { body: [event(1, { kind: "Prompt", text: "Hello agent" })] }
    });

    render(<AgentView id="agent-1" />);
    expect(await screen.findByText("Working…")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /^Stop/ })).toBeInTheDocument();
    act(() => handleServerEvent({ id: null, type: "agent.updated", data: JSON.stringify({ sessionId: "agent-1", session: session({ status: "Idle", revision: 4 }) }) }));

    await waitFor(() => expect(screen.queryByText("Working…")).not.toBeInTheDocument());
    expect(screen.queryByRole("button", { name: /^Stop/ })).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Send ↑" })).toBeInTheDocument();
  });

  it.each(["claude-code", "codex"])("render_should_say_ended_without_plugin_hint_for_stopped_observed_%s_session", async (agentId) => {
    connectFakeHost({
      "GET /api/agents/agent-1": { body: session({ kind: "Observed", agentId, status: "Stopped", isLive: false }) },
      "GET /api/agents/agent-1/events": { body: [] }
    });

    useHooks("NotInstalled", "NotInstalled");
    render(<AgentView id="agent-1" />);

    expect(await screen.findByText("Session ended in the terminal.")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Continue in Laneforge" })).toBeInTheDocument();
    expect(screen.queryByText(/plugin/i)).not.toBeInTheDocument();
    expect(screen.queryByLabelText("Message the terminal session")).not.toBeInTheDocument();
  });

  it.each([
    ["claude-code", "Claude"],
    ["codex", "Codex"]
  ])("render_should_say_not_connected_for_running_observed_%s_session_with_plugin", async (agentId, name) => {
    connectFakeHost({
      "GET /api/agents/agent-1": { body: session({ kind: "Observed", agentId, status: "Running", isLive: false }) },
      "GET /api/agents/agent-1/events": { body: [] }
    });

    useHooks("Installed", "Installed");
    render(<AgentView id="agent-1" />);

    expect(await screen.findByText(`Not connected. Laneforge connects when ${name} next calls the plugin.`)).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Install plugin" })).not.toBeInTheDocument();
  });

  it.each([
    ["claude-code", "Not connected. The Laneforge plugin for Claude is not installed."],
    ["codex", "Not connected. The Laneforge plugin for Codex is not installed."]
  ])("render_should_offer_install_when_%s_plugin_is_not_installed", async (agentId, text) => {
    connectFakeHost({
      "GET /api/agents/agent-1": { body: session({ kind: "Observed", agentId, status: "Running", isLive: false }) },
      "GET /api/agents/agent-1/events": { body: [] }
    });

    useHooks("NotInstalled", "NotInstalled");
    render(<AgentView id="agent-1" />);

    expect(await screen.findByText(text)).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Install plugin" })).toBeInTheDocument();
  });

  it("render_should_offer_trust_when_codex_plugin_hooks_are_not_trusted", async () => {
    connectFakeHost({
      "GET /api/agents/agent-1": { body: session({ kind: "Observed", agentId: "codex", status: "Running", isLive: false }) },
      "GET /api/agents/agent-1/events": { body: [] }
    });

    useHooks("Installed", "Untrusted");
    render(<AgentView id="agent-1" />);

    expect(await screen.findByText("Not connected. The Laneforge plugin for Codex is not trusted.")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Trust plugin" })).toBeInTheDocument();
  });

  it("render_should_update_bar_when_plugin_status_arrives", async () => {
    connectFakeHost({
      "GET /api/agents/agent-1": { body: session({ kind: "Observed", status: "Running", isLive: false }) },
      "GET /api/agents/agent-1/events": { body: [] }
    });

    useHooks("Installed", "Installed");
    render(<AgentView id="agent-1" />);
    expect(await screen.findByText("Not connected. Laneforge connects when Claude next calls the plugin.")).toBeInTheDocument();
    act(() => handleServerEvent({
      id: null,
      type: "agent.availability-changed",
      data: JSON.stringify({ agent: catalogAgent({ hooks: { status: "NotInstalled", message: null } }) })
    }));

    expect(await screen.findByText("Not connected. The Laneforge plugin for Claude is not installed.")).toBeInTheDocument();
  });

  it("render_should_explain_codex_delivery_for_connected_observed_session", async () => {
    connectFakeHost({
      "GET /api/agents/agent-1": {
        body: session({ kind: "Observed", agentId: "codex", isLive: false, isConnected: true })
      },
      "GET /api/agents/agent-1/events": { body: [] }
    });

    render(<AgentView id="agent-1" />);

    expect(await screen.findByText(/Codex receives queued messages/)).toBeInTheDocument();
    expect(screen.getByLabelText("Message the terminal session")).toBeInTheDocument();
  });

  it("send_should_queue_message_for_connected_observed_session", async () => {
    const connected = session({ kind: "Observed", status: "Running", isLive: false, isConnected: true });
    const sent: string[] = [];
    connectFakeHost({
      "GET /api/agents/agent-1": { body: connected },
      "GET /api/agents/agent-1/events": { body: [] },
      "POST /api/agents/agent-1/messages": (init) => {
        const prompt = (JSON.parse(String(init?.body)) as { prompt: string }).prompt;
        sent.push(prompt);
        return {
          status: 202,
          body: { ...connected, revision: 1, queuedMessages: [{ id: "m-1", text: prompt, createdAt: "2026-11-25T10:00:00Z", state: "Queued", updatedAt: "2026-11-25T10:00:00Z" }] }
        };
      },
      "DELETE /api/agents/agent-1/messages/m-1": { body: { ...connected, revision: 2 } }
    });

    render(<AgentView id="agent-1" />);
    const input = await screen.findByLabelText("Message the terminal session");
    fireEvent.change(input, { target: { value: "Run the tests" } });
    fireEvent.keyDown(input, { key: "Enter", ctrlKey: true });

    expect(await screen.findByText("Run the tests")).toBeInTheDocument();
    expect(screen.getByText("Waiting for the agent to finish its reply")).toBeInTheDocument();
    expect(sent).toEqual(["Run the tests"]);
    expect(screen.queryByText(/Not connected/)).not.toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Cancel message: Run the tests" }));

    await waitFor(() => expect(screen.queryByText("Run the tests")).not.toBeInTheDocument());
  });

  it("open_should_mark_unread_response_read_and_scroll_to_it", async () => {
    const unread = session({ lastResponseSequence: 2, reviewedSequence: null, revision: 1 });
    const scrolled: string[] = [];
    const original = Element.prototype.scrollIntoView;
    Element.prototype.scrollIntoView = function scrollIntoView(this: Element) {
      scrolled.push(this.getAttribute("data-key") ?? "");
    };
    const requests = connectFakeHost({
      "GET /api/agents/agent-1": { body: unread },
      "GET /api/agents/agent-1/events": {
        body: [event(1, { kind: "Prompt", text: "Fix it" }), event(2, { text: "Fixed the login form." })]
      },
      "POST /api/agents/agent-1/read": { body: { ...unread, reviewedSequence: 2, revision: 2 } }
    });

    try {
      render(<AgentView id="agent-1" focusSequence={2} />);

      expect(await screen.findByText("Fixed the login form.")).toBeInTheDocument();
      await waitFor(() => expect(agentsStore.get()["agent-1"].reviewedSequence).toBe(2));
      expect(requests).toHaveBeenCalledWith(expect.stringContaining("/api/agents/agent-1/read"), expect.objectContaining({ method: "POST" }));
      expect(scrolled).toEqual(["2"]);
    } finally {
      Element.prototype.scrollIntoView = original;
    }
  });

  it("new_response_should_stay_unread_while_the_window_is_not_focused", async () => {
    const read = session({ lastResponseSequence: 2, reviewedSequence: 2, revision: 1 });
    const requests = connectFakeHost({
      "GET /api/agents/agent-1": { body: read },
      "GET /api/agents/agent-1/events": { body: [event(2, { text: "First answer" })] },
      "POST /api/agents/agent-1/read": { body: { ...read, lastResponseSequence: 4, reviewedSequence: 4, revision: 3 } }
    });
    const hasFocus = document.hasFocus;
    document.hasFocus = () => false;

    try {
      render(<AgentView id="agent-1" />);
      expect(await screen.findByText("First answer")).toBeInTheDocument();

      act(() => handleServerEvent({ id: null, type: "agent.updated", data: JSON.stringify({ sessionId: read.id, session: { ...read, lastResponseSequence: 4, revision: 2 } }) }));
      expect(requests).not.toHaveBeenCalledWith(expect.stringContaining("/read"), expect.anything());

      document.hasFocus = () => true;
      act(() => window.dispatchEvent(new Event("focus")));

      await waitFor(() => expect(agentsStore.get()["agent-1"].reviewedSequence).toBe(4));
    } finally {
      document.hasFocus = hasFocus;
    }
  });

  it("failed_resume_should_offer_a_new_session_and_keep_the_unanswered_prompt", async () => {
    const failed = session({ status: "Failed" });
    const requests = connectFakeHost({
      "GET /api/agents/agent-1": { body: failed },
      "GET /api/agents/agent-1/events": {
        body: [event(1, { kind: "Prompt", text: "Fix the login" }), event(2, { kind: "Error", errorCode: "Agent.ResumeFailed" }), event(3, { kind: "Status", status: "Failed" })]
      },
      "POST /api/agents/agent-1/clear": { body: { ...failed, status: "Idle", externalSessionId: null, revision: 1 } }
    });
    render(<AgentView id="agent-1" />);

    await userEvent.click(await screen.findByRole("button", { name: "Start new session" }));

    await waitFor(() => expect(screen.getByLabelText("Message the agent")).toHaveValue("Fix the login"));
    expect(requests).toHaveBeenCalledWith(expect.stringContaining("/api/agents/agent-1/clear"), expect.objectContaining({ method: "POST" }));
    expect(screen.queryByRole("button", { name: "Start new session" })).not.toBeInTheDocument();
  });
});
