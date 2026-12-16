import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { AgentCatalogEntry } from "../../api/types/agentCatalog";
import { connectFakeHost } from "../../test/fakeHost";
import { agentCatalog, catalogAgent, codexAgent, displayText } from "../../test/fixtures";
import { agentCatalogStore, initialAgentCatalogState } from "../agentCatalog/agentCatalogStore";
import { AgentCatalogSettings } from "./AgentCatalogSettings";

const toast = vi.hoisted(() => ({ success: vi.fn(), error: vi.fn(), warning: vi.fn(), dismiss: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

function useCatalog(agents: AgentCatalogEntry[]) {
  agentCatalogStore.set({ ...initialAgentCatalogState, loaded: true, catalog: agentCatalog({ agents }) });
}

describe("AgentCatalogSettings", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("render_should_show_ready_agents_without_install_buttons", () => {
    connectFakeHost({});
    render(<AgentCatalogSettings />);

    expect(screen.getAllByText("Ready")).toHaveLength(2);
    expect(screen.getAllByText("Plugin installed")).toHaveLength(2);
    expect(screen.queryByRole("button", { name: "Install plugin" })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Trust hooks" })).not.toBeInTheDocument();
  });

  it("render_should_offer_install_and_trust_for_missing_plugin_and_untrusted_hooks", () => {
    useCatalog([catalogAgent({ hooks: { status: "NotInstalled", message: null } }), codexAgent({ hooks: { status: "Untrusted", message: null } })]);
    connectFakeHost({});
    render(<AgentCatalogSettings />);

    expect(screen.getByText("Plugin not installed")).toBeInTheDocument();
    expect(screen.getByText("Hooks not trusted")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Install plugin" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Trust hooks" })).toBeInTheDocument();
  });

  it("render_should_show_the_readiness_message_and_backend_warnings", () => {
    useCatalog([
      catalogAgent({
        readiness: { ...catalogAgent().readiness, state: "NotReady", failedStep: "SignIn", message: displayText("Sign in to Claude Code first.") }
      }),
      codexAgent({
        readiness: {
          ...codexAgent().readiness,
          state: "Warning",
          warnings: [{ kind: "DaemonNotRunning", message: displayText("The Codex app server is not running.") }]
        }
      })
    ]);
    connectFakeHost({});
    render(<AgentCatalogSettings />);

    expect(screen.getByText("Not ready")).toBeInTheDocument();
    expect(screen.getByText("Sign in to Claude Code first.")).toBeInTheDocument();
    expect(screen.getByText("Ready with warnings")).toBeInTheDocument();
    expect(screen.getByText("The Codex app server is not running.")).toBeInTheDocument();
  });

  it("install_should_post_to_the_agent_and_show_the_new_status", async () => {
    useCatalog([catalogAgent({ hooks: { status: "NotInstalled", message: null } }), codexAgent()]);
    const fetcher = connectFakeHost({ "POST /api/agent-catalog/claude-code/hooks": { body: catalogAgent() } });
    render(<AgentCatalogSettings />);

    await userEvent.click(screen.getByRole("button", { name: "Install plugin" }));

    expect(await screen.findAllByText("Plugin installed")).toHaveLength(2);
    expect(fetcher.mock.calls.some(([url, init]) => String(url).endsWith("/api/agent-catalog/claude-code/hooks") && (init as RequestInit).method === "POST")).toBe(true);
    expect(toast.success).toHaveBeenCalledWith("Laneforge plugin for Claude Code is ready. New terminal sessions connect.");
  });

  it("install_should_show_the_host_error_when_it_fails", async () => {
    useCatalog([catalogAgent({ hooks: { status: "NotInstalled", message: null } }), codexAgent()]);
    connectFakeHost({
      "POST /api/agent-catalog/claude-code/hooks": { status: 502, body: { title: "Install failed", detail: "claude plugin install exited with 1", errorCode: "Plugin.InstallFailed" } }
    });
    render(<AgentCatalogSettings />);

    await userEvent.click(screen.getByRole("button", { name: "Install plugin" }));

    await vi.waitFor(() => expect(toast.error).toHaveBeenCalledWith("claude plugin install exited with 1"));
  });

  it("check_again_should_replace_the_agent_entry", async () => {
    useCatalog([catalogAgent(), codexAgent({ readiness: { ...codexAgent().readiness, state: "NotReady", message: displayText("Codex was not found.") } })]);
    connectFakeHost({ "POST /api/agent-catalog/codex/check": { body: codexAgent() } });
    render(<AgentCatalogSettings />);
    expect(screen.getByText("Codex was not found.")).toBeInTheDocument();

    const buttons = screen.getAllByRole("button", { name: "Check again" });
    await userEvent.click(buttons[1]);

    await vi.waitFor(() => expect(screen.queryByText("Codex was not found.")).not.toBeInTheDocument());
    expect(screen.getAllByText("Ready")).toHaveLength(2);
  });

  it("render_should_show_the_load_error_without_agents", () => {
    agentCatalogStore.set({ ...initialAgentCatalogState, error: "Agent status could not be loaded." });
    connectFakeHost({});
    render(<AgentCatalogSettings />);

    expect(within(document.body).getByText("Agent status could not be loaded.")).toBeInTheDocument();
  });
});
