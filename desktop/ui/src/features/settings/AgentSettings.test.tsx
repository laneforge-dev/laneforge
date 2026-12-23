import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi, type Mock } from "vitest";
import type { AgentCatalogEntry } from "../../api/types/agentCatalog";
import { connectFakeHost } from "../../test/fakeHost";
import { agentCatalog, catalogAgent, codexAgent, displayText, settings } from "../../test/fixtures";
import { agentCatalogStore, initialAgentCatalogState } from "../../domain/agentCatalog/agentCatalogStore";
import { settingsStore } from "../../state/stores";
import { AgentCheckStatus, AgentSettings } from "./AgentSettings";

const toast = vi.hoisted(() => ({ success: vi.fn(), error: vi.fn(), warning: vi.fn(), dismiss: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

function useCatalog(agents: AgentCatalogEntry[]) {
  agentCatalogStore.set({ ...initialAgentCatalogState, loaded: true, catalog: agentCatalog({ agents }) });
}

function card(name: string) {
  return within(screen.getByRole("region", { name }));
}

function putCalls(fetcher: Mock) {
  return fetcher.mock.calls.filter(([, init]) => (init as RequestInit | undefined)?.method === "PUT");
}

describe("AgentSettings", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    settingsStore.set(settings({ agents: [{ agentId: "claude-code", executablePath: "/bin/claude" }] }));
  });

  it("render_should_show_ready_cards_with_version_executable_and_plugin", () => {
    connectFakeHost({});
    render(<AgentSettings />);

    expect(card("Claude").getByText("Ready")).toBeInTheDocument();
    expect(card("Claude").getByText("2.1.0")).toBeInTheDocument();
    expect(card("Claude").getByText((_, element) => element?.getAttribute("tabindex") === "0" && element.textContent === "/bin/claude")).toBeInTheDocument();
    expect(card("Claude").getByText("Custom path")).toBeInTheDocument();
    expect(card("Codex").getByText((_, element) => element?.getAttribute("tabindex") === "0" && element.textContent === "/usr/local/bin/codex")).toBeInTheDocument();
    expect(screen.getAllByText("Plugin installed")).toHaveLength(2);
    expect(screen.queryByText("Needs attention")).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Install plugin" })).not.toBeInTheDocument();
  });

  it("render_should_list_hook_problems_on_top_with_their_own_fix", () => {
    useCatalog([catalogAgent({ hooks: { status: "NotInstalled", message: null } }), codexAgent({ hooks: { status: "Untrusted", message: null } })]);
    connectFakeHost({});
    render(<AgentSettings />);

    const claude = card("Claude");
    expect(claude.getByText("Needs attention")).toBeInTheDocument();
    expect(within(claude.getByRole("group", { name: "Plugin not installed" })).getByRole("button", { name: "Install plugin" })).toBeInTheDocument();
    expect(claude.getByText("Terminal sessions stay view only until the plugin is installed.")).toBeInTheDocument();
    expect(within(card("Codex").getByRole("group", { name: "Plugin not trusted" })).getByRole("button", { name: "Trust plugin" })).toBeInTheDocument();
  });

  it("render_should_show_readiness_failures_and_warnings_as_problems", () => {
    useCatalog([
      catalogAgent({
        readiness: { ...catalogAgent().readiness, state: "NotReady", failedStep: "SignIn", message: displayText("Sign in to Claude first.") }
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
    render(<AgentSettings />);

    const notReady = within(card("Claude").getByRole("group", { name: "Not ready" }));
    expect(notReady.getByText("Sign in to Claude first.")).toBeInTheDocument();
    expect(notReady.getByRole("button", { name: "Check again" })).toBeEnabled();
    const warning = within(card("Codex").getByRole("group", { name: "Codex app server is not running" }));
    expect(warning.getByText("The Codex app server is not running.")).toBeInTheDocument();
    expect(warning.queryByRole("button")).not.toBeInTheDocument();
  });

  it("render_should_show_a_warning_once_when_the_readiness_message_repeats_it", () => {
    const text = "Your Claude sign-in expires on 2026-12-18. Sign in again soon.";
    useCatalog([
      catalogAgent({
        readiness: { ...catalogAgent().readiness, state: "Warning", message: displayText(text), warnings: [{ kind: "SignInExpiresSoon", message: displayText(text) }] }
      }),
      codexAgent()
    ]);
    connectFakeHost({});
    render(<AgentSettings />);

    expect(screen.getAllByText(text)).toHaveLength(1);
    expect(screen.getByText("Sign-in expires soon")).toBeInTheDocument();
  });

  it("render_should_translate_warnings_and_hook_messages_by_code", () => {
    useCatalog([
      catalogAgent({
        readiness: {
          ...catalogAgent().readiness,
          state: "Warning",
          warnings: [{ kind: "ApiKeyBilling", message: { code: "Readiness.ApiKeyBilling", text: "fallback", values: { agent: "Claude" } } }]
        },
        hooks: { status: "Outdated", message: { code: "Hooks.VersionMismatch", text: "fallback", values: { installed: "1", expected: "2" } } }
      }),
      codexAgent()
    ]);
    connectFakeHost({});
    render(<AgentSettings />);

    expect(screen.getByText("The plugin is version 1, but Laneforge needs 2.")).toBeInTheDocument();
    expect(screen.getByText("Claude uses an API key. Usage is billed to that key.")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Reinstall plugin" })).toBeInTheDocument();
  });

  it("install_should_post_to_the_agent_and_show_the_new_status", async () => {
    useCatalog([catalogAgent({ hooks: { status: "NotInstalled", message: null } }), codexAgent()]);
    const fetcher = connectFakeHost({ "POST /api/agent-catalog/claude-code/hooks": { body: catalogAgent() } });
    render(<AgentSettings />);

    await userEvent.click(screen.getByRole("button", { name: "Install plugin" }));

    expect(await screen.findAllByText("Plugin installed")).toHaveLength(2);
    expect(fetcher.mock.calls.some(([url, init]) => String(url).endsWith("/api/agent-catalog/claude-code/hooks") && (init as RequestInit).method === "POST")).toBe(true);
  });

  it("install_should_show_the_host_error_when_it_fails", async () => {
    useCatalog([catalogAgent({ hooks: { status: "NotInstalled", message: null } }), codexAgent()]);
    connectFakeHost({
      "POST /api/agent-catalog/claude-code/hooks": { status: 502, body: { title: "Install failed", detail: "claude plugin install exited with 1", errorCode: "Plugin.InstallFailed" } }
    });
    render(<AgentSettings />);

    await userEvent.click(screen.getByRole("button", { name: "Install plugin" }));

    await vi.waitFor(() => expect(toast.error).toHaveBeenCalledWith("claude plugin install exited with 1"));
  });

  it("check_again_should_replace_the_agent_entry", async () => {
    useCatalog([catalogAgent(), codexAgent({ readiness: { ...codexAgent().readiness, state: "NotReady", message: displayText("Codex was not found.") } })]);
    connectFakeHost({ "POST /api/agent-catalog/codex/check": { body: codexAgent() } });
    render(<AgentSettings />);

    await userEvent.click(card("Codex").getByRole("button", { name: "Check again" }));

    await vi.waitFor(() => expect(screen.queryByText("Codex was not found.")).not.toBeInTheDocument());
    expect(screen.getAllByText("Ready")).toHaveLength(2);
  });

  it("checking_should_show_the_card_as_checking", () => {
    agentCatalogStore.set({ ...initialAgentCatalogState, loaded: true, catalog: agentCatalog(), checking: ["codex"] });
    connectFakeHost({});
    render(<AgentSettings />);

    expect(card("Codex").getByText("Checking…")).toBeInTheDocument();
    expect(card("Claude").getByText("Ready")).toBeInTheDocument();
  });

  it("check_all_should_check_every_agent", async () => {
    const fetcher = connectFakeHost({
      "POST /api/agent-catalog/claude-code/check": { body: catalogAgent() },
      "POST /api/agent-catalog/codex/check": { body: codexAgent() }
    });
    render(<AgentCheckStatus />);

    await userEvent.click(screen.getByRole("button", { name: "Check all agents again" }));

    await vi.waitFor(() => expect(fetcher.mock.calls.filter(([url]) => String(url).endsWith("/check"))).toHaveLength(2));
    expect(await screen.findByText(/^Checked just now/)).toBeInTheDocument();
  });

  it("render_should_show_the_load_error_with_a_retry", () => {
    agentCatalogStore.set({ ...initialAgentCatalogState, error: "Agent status could not be loaded." });
    connectFakeHost({});
    render(<AgentSettings />);

    expect(screen.getByRole("alert")).toHaveTextContent("Agent status could not be loaded.");
    expect(screen.getByRole("button", { name: "Try again" })).toBeInTheDocument();
  });

  it("change_executable_should_save_another_path", async () => {
    const fetcher = connectFakeHost({
      "PUT /api/settings": (init) => ({ body: settings(JSON.parse(String(init?.body))) }),
      "POST /api/agent-catalog/codex/check": { body: codexAgent() }
    });
    render(<AgentSettings />);

    await userEvent.click(card("Codex").getByRole("button", { name: "Change executable" }));
    const dialog = within(await screen.findByRole("dialog", { name: "Codex executable" }));
    expect(dialog.getByRole("radio", { name: "Find automatically" })).toBeChecked();
    expect(dialog.getByText("/usr/local/bin/codex")).toBeInTheDocument();
    await userEvent.type(dialog.getByLabelText("Codex path"), "/opt/codex");
    await userEvent.click(dialog.getByRole("button", { name: "Use this executable" }));

    await vi.waitFor(() => expect(putCalls(fetcher)).toHaveLength(1));
    expect(JSON.parse(String(putCalls(fetcher)[0][1]?.body))).toEqual({ agents: [{ agentId: "codex", executablePath: "/opt/codex" }] });
    await vi.waitFor(() => expect(screen.queryByRole("dialog")).not.toBeInTheDocument());
  });

  it("change_executable_should_keep_the_dialog_open_when_saving_fails", async () => {
    const fetcher = connectFakeHost({ "PUT /api/settings": { status: 503, body: { title: "Host unavailable" } } });
    render(<AgentSettings />);

    await userEvent.click(card("Codex").getByRole("button", { name: "Change executable" }));
    const dialog = within(await screen.findByRole("dialog", { name: "Codex executable" }));
    await userEvent.type(dialog.getByLabelText("Codex path"), "/opt/codex");
    await userEvent.click(dialog.getByRole("button", { name: "Use this executable" }));

    await vi.waitFor(() => expect(putCalls(fetcher)).toHaveLength(1));
    await new Promise((resolve) => setTimeout(resolve, 20));
    expect(screen.getByRole("dialog", { name: "Codex executable" })).toBeInTheDocument();
  });

  it("change_executable_should_save_automatic_detection_as_null", async () => {
    const fetcher = connectFakeHost({
      "PUT /api/settings": { body: settings() },
      "POST /api/agent-catalog/claude-code/check": { body: catalogAgent() }
    });
    render(<AgentSettings />);

    await userEvent.click(card("Claude").getByRole("button", { name: "Change executable" }));
    const dialog = within(await screen.findByRole("dialog", { name: "Claude executable" }));
    expect(dialog.queryByText("/usr/local/bin/claude")).not.toBeInTheDocument();
    await userEvent.click(dialog.getByRole("radio", { name: "Find automatically" }));
    await userEvent.click(dialog.getByRole("button", { name: "Use this executable" }));

    await vi.waitFor(() => expect(putCalls(fetcher)).toHaveLength(1));
    expect(JSON.parse(String(putCalls(fetcher)[0][1]?.body))).toEqual({ agents: [{ agentId: "claude-code", executablePath: null }] });
    expect(settingsStore.get()?.agents).toEqual([]);
  });

  it("change_executable_should_keep_the_dialog_open_with_the_field_error", async () => {
    connectFakeHost({
      "PUT /api/settings": {
        status: 400,
        body: { title: "Validation failed", errorCode: "Validation.Failed", fieldErrors: [{ field: "agents[0].executablePath", code: "Settings.PathInvalid", text: "Codex path must be an absolute path to an existing file.", values: {} }] }
      }
    });
    render(<AgentSettings />);

    await userEvent.click(card("Codex").getByRole("button", { name: "Change executable" }));
    const dialog = within(await screen.findByRole("dialog"));
    await userEvent.type(dialog.getByLabelText("Codex path"), "codex");
    await userEvent.click(dialog.getByRole("button", { name: "Use this executable" }));

    expect(await dialog.findByRole("alert")).toHaveTextContent("Codex path must be an absolute path to an existing file.");
    expect(dialog.getByLabelText("Codex path")).toBeInvalid();
  });

  it("change_executable_should_not_save_without_a_path", async () => {
    const fetcher = connectFakeHost({});
    render(<AgentSettings />);

    await userEvent.click(card("Codex").getByRole("button", { name: "Change executable" }));
    const dialog = within(await screen.findByRole("dialog"));
    await userEvent.click(dialog.getByRole("radio", { name: "Custom path" }));
    await userEvent.click(dialog.getByRole("button", { name: "Use this executable" }));

    expect(dialog.getByRole("alert")).toHaveTextContent("Enter a path, or choose Find automatically.");
    expect(putCalls(fetcher)).toHaveLength(0);
  });
});
