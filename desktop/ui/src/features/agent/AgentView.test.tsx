import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it } from "vitest";
import { handleServerEvent } from "../../state/serverEventBridge";
import { agentEventsStore, agentsStore, radarStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { event, session } from "../../test/fixtures";
import type { PluginStatus } from "../../api/types/plugins";
import { initialPluginsState, pluginsStore, resetPluginAnnouncement } from "../plugins/pluginsStore";
import { AgentView } from "./AgentView";

function plugins(claude: PluginStatus, codex: PluginStatus) {
  return {
    plugins: [
      { vendor: "ClaudeCode", status: claude },
      { vendor: "Codex", status: codex }
    ]
  };
}

describe("AgentView", () => {
  beforeEach(() => {
    agentsStore.set({});
    agentEventsStore.set({});
    radarStore.set({});
    pluginsStore.set(initialPluginsState);
    resetPluginAnnouncement();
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

  it("render_should_be_view_only_without_stop_for_observed_agent", async () => {
    const observed = session({ kind: "Observed", status: "Running", isLive: false });
    connectFakeHost({
      "GET /api/agents/agent-1": { body: observed },
      "GET /api/agents/agent-1/events": { body: [] }
    });

    render(<AgentView id="agent-1" />);

    expect(await screen.findByText("Not connected. Laneforge connects when Claude Code next calls the plugin.")).toBeInTheDocument();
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
    act(() => handleServerEvent({ type: "agent.updated", data: JSON.stringify(session({ status: "Idle", revision: 4 })) }));

    await waitFor(() => expect(screen.queryByText("Working…")).not.toBeInTheDocument());
    expect(screen.queryByRole("button", { name: /^Stop/ })).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Send ↑" })).toBeInTheDocument();
  });

  it("create_pr_should_wait_for_explicit_confirmation_and_send_title_and_body", async () => {
    const requests: unknown[] = [];
    connectFakeHost({
      "GET /api/agents/agent-1": { body: session() },
      "GET /api/agents/agent-1/events": { body: [] },
      "POST /api/agents/agent-1/pull-request": (init) => {
        requests.push(JSON.parse(String(init?.body)));
        return { body: { url: "https://github.com/laneforge-dev/laneforge/pull/42" } };
      }
    });

    render(<AgentView id="agent-1" />);
    fireEvent.click(await screen.findByRole("button", { name: "Create PR…" }));

    expect(requests).toEqual([]);
    fireEvent.change(screen.getByLabelText("Title"), { target: { value: "Ship safe PR creation" } });
    fireEvent.change(screen.getByLabelText("Summary"), { target: { value: "Checks every prerequisite first." } });
    fireEvent.click(screen.getByRole("button", { name: "Create PR" }));

    await waitFor(() => expect(requests).toEqual([{
      title: "Ship safe PR creation",
      body: "Checks every prerequisite first.",
      confirmed: true
    }]));
  });

  it.each(["ClaudeCode", "Codex"] as const)("render_should_say_ended_without_plugin_hint_for_stopped_observed_%s_session", async (vendor) => {
    connectFakeHost({
      "GET /api/agents/agent-1": { body: session({ kind: "Observed", vendor, status: "Stopped", isLive: false }) },
      "GET /api/agents/agent-1/events": { body: [] },
      "GET /api/plugins": { body: plugins("NotInstalled", "NotInstalled") }
    });

    render(<AgentView id="agent-1" />);

    expect(await screen.findByText("Session ended in the terminal.")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Continue in Laneforge" })).toBeInTheDocument();
    expect(screen.queryByText(/plugin/i)).not.toBeInTheDocument();
    expect(screen.queryByLabelText("Message the terminal session")).not.toBeInTheDocument();
  });

  it.each([
    ["ClaudeCode", "Claude Code"],
    ["Codex", "Codex"]
  ] as const)("render_should_say_not_connected_for_running_observed_%s_session_with_plugin", async (vendor, name) => {
    connectFakeHost({
      "GET /api/agents/agent-1": { body: session({ kind: "Observed", vendor, status: "Running", isLive: false }) },
      "GET /api/agents/agent-1/events": { body: [] },
      "GET /api/plugins": { body: plugins("Installed", "Installed") }
    });

    render(<AgentView id="agent-1" />);

    expect(await screen.findByText(`Not connected. Laneforge connects when ${name} next calls the plugin.`)).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Install plugin" })).not.toBeInTheDocument();
  });

  it.each([
    ["ClaudeCode", "Not connected. The Laneforge plugin for Claude Code is not installed."],
    ["Codex", "Not connected. The Laneforge plugin for Codex is not installed."]
  ] as const)("render_should_offer_install_when_%s_plugin_is_not_installed", async (vendor, text) => {
    connectFakeHost({
      "GET /api/agents/agent-1": { body: session({ kind: "Observed", vendor, status: "Running", isLive: false }) },
      "GET /api/agents/agent-1/events": { body: [] },
      "GET /api/plugins": { body: plugins("NotInstalled", "NotInstalled") }
    });

    render(<AgentView id="agent-1" />);

    expect(await screen.findByText(text)).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Install plugin" })).toBeInTheDocument();
  });

  it("render_should_offer_trust_when_codex_plugin_hooks_are_not_trusted", async () => {
    connectFakeHost({
      "GET /api/agents/agent-1": { body: session({ kind: "Observed", vendor: "Codex", status: "Running", isLive: false }) },
      "GET /api/agents/agent-1/events": { body: [] },
      "GET /api/plugins": { body: plugins("Installed", "HooksUntrusted") }
    });

    render(<AgentView id="agent-1" />);

    expect(await screen.findByText("Not connected. The Laneforge plugin hooks for Codex are not trusted.")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Trust hooks" })).toBeInTheDocument();
  });

  it("render_should_update_bar_when_plugin_status_arrives", async () => {
    connectFakeHost({
      "GET /api/agents/agent-1": { body: session({ kind: "Observed", status: "Running", isLive: false }) },
      "GET /api/agents/agent-1/events": { body: [] },
      "GET /api/plugins": { body: plugins("Checking", "Checking") }
    });

    render(<AgentView id="agent-1" />);
    expect(await screen.findByText("Not connected. Laneforge connects when Claude Code next calls the plugin.")).toBeInTheDocument();
    act(() => handleServerEvent({ type: "plugins.updated", data: JSON.stringify(plugins("NotInstalled", "Installed")) }));

    expect(await screen.findByText("Not connected. The Laneforge plugin for Claude Code is not installed.")).toBeInTheDocument();
  });

  it("render_should_explain_codex_delivery_for_connected_observed_session", async () => {
    connectFakeHost({
      "GET /api/agents/agent-1": {
        body: session({ kind: "Observed", vendor: "Codex", isLive: false, isConnected: true })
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
    fireEvent.keyDown(input, { key: "Enter" });

    expect(await screen.findByText("Run the tests")).toBeInTheDocument();
    expect(screen.getByText("Waiting for the agent to finish its turn")).toBeInTheDocument();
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

      act(() => handleServerEvent({ type: "agent.updated", data: JSON.stringify({ ...read, lastResponseSequence: 4, revision: 2 }) }));
      expect(requests).not.toHaveBeenCalledWith(expect.stringContaining("/read"), expect.anything());

      document.hasFocus = () => true;
      act(() => window.dispatchEvent(new Event("focus")));

      await waitFor(() => expect(agentsStore.get()["agent-1"].reviewedSequence).toBe(4));
    } finally {
      document.hasFocus = hasFocus;
    }
  });
});
