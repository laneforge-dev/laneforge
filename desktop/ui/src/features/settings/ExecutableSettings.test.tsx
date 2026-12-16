import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi, type Mock } from "vitest";
import { agentCatalogStore } from "../agentCatalog/agentCatalogStore";
import { settingsStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { agentCatalog, catalogAgent, codexAgent, settings } from "../../test/fixtures";
import { ExecutableSettings } from "./ExecutableSettings";

function putCalls(fetcher: Mock) {
  return fetcher.mock.calls.filter(([, init]) => (init as RequestInit | undefined)?.method === "PUT");
}

function withCodex(entry: ReturnType<typeof codexAgent>) {
  agentCatalogStore.set((current) => ({ ...current, catalog: agentCatalog({ agents: [catalogAgent(), entry] }) }));
}

describe("ExecutableSettings", () => {
  beforeEach(() => settingsStore.set(settings({ agents: [{ agentId: "claude-code", executablePath: "/bin/claude" }] })));

  it("render_should_fill_fields_from_stored_settings", () => {
    connectFakeHost({});
    render(<ExecutableSettings />);

    expect(screen.getByLabelText("Claude Code executable")).toHaveValue("/bin/claude");
    expect(screen.getByLabelText("Codex executable")).toHaveValue("");
  });

  it("render_should_show_the_detected_path_when_the_field_is_empty", () => {
    connectFakeHost({});
    render(<ExecutableSettings />);

    expect(screen.getByText("/usr/local/bin/codex")).toBeInTheDocument();
    expect(screen.getByText("Custom path")).toBeInTheDocument();
  });

  it("render_should_show_the_not_found_hint_when_the_agent_has_no_executable", () => {
    withCodex(codexAgent({ readiness: { ...codexAgent().readiness, state: "NotReady", executablePath: null } }));
    connectFakeHost({});
    render(<ExecutableSettings />);

    expect(screen.getByText("Not found. Install Codex or choose its path.")).toBeInTheDocument();
  });

  it("render_should_show_versions_git_and_github", () => {
    connectFakeHost({});
    render(<ExecutableSettings />);

    expect(screen.getByText("Claude Code 2.1.0 · Codex 0.178.0")).toBeInTheDocument();
    expect(screen.getByText("/usr/bin/git · 2.50.0")).toBeInTheDocument();
    expect(screen.getByText("gh · 2.80.0 · octocat")).toBeInTheDocument();
  });

  it("blur_should_show_field_error_when_host_rejects_path", async () => {
    connectFakeHost({
      "PUT /api/settings": {
        status: 400,
        body: { title: "Validation failed", errorCode: "Validation.Failed", fieldErrors: [{ field: "agents[0].executablePath", code: "Settings.PathInvalid", text: "Codex path must be an absolute path to an existing file.", values: {} }] }
      }
    });
    render(<ExecutableSettings />);

    await userEvent.type(screen.getByLabelText("Codex executable"), "codex");
    await userEvent.tab();

    expect(await screen.findByText("Codex path must be an absolute path to an existing file.")).toBeInTheDocument();
  });

  it("blur_should_save_empty_path_as_null", async () => {
    const fetcher = connectFakeHost({
      "PUT /api/settings": { body: settings() },
      "POST /api/agent-catalog/claude-code/check": { body: catalogAgent() }
    });
    render(<ExecutableSettings />);

    await userEvent.clear(screen.getByLabelText("Claude Code executable"));
    await userEvent.tab();

    expect(JSON.parse(String(putCalls(fetcher)[0][1]?.body))).toEqual({ defaultMode: "acceptEdits", agents: [{ agentId: "claude-code", executablePath: null }] });
    expect(settingsStore.get()?.agents).toEqual([]);
  });

  it("blur_should_not_save_when_path_is_unchanged", async () => {
    const fetcher = connectFakeHost({});
    render(<ExecutableSettings />);

    await userEvent.click(screen.getByLabelText("Claude Code executable"));
    await userEvent.tab();

    expect(putCalls(fetcher)).toHaveLength(0);
  });

  it("editor_should_offer_detected_editors_and_save_a_choice", async () => {
    const fetcher = connectFakeHost({
      "GET /api/settings/editors": { body: { editors: [{ id: "vscode", name: "Visual Studio Code" }, { id: "zed", name: "Zed" }] } },
      "PUT /api/settings": (init) => ({ body: settings(JSON.parse(String(init?.body))) })
    });
    render(<ExecutableSettings />);

    expect(await screen.findByRole("option", { name: "Automatic (Visual Studio Code)" })).toBeInTheDocument();
    await userEvent.selectOptions(screen.getByLabelText("Editor"), "zed");

    await vi.waitFor(() => expect(putCalls(fetcher)).toHaveLength(1));
    expect(JSON.parse(String((putCalls(fetcher)[0][1] as RequestInit).body))).toMatchObject({ editor: "zed" });
  });

  it("editor_should_use_the_shared_settings_select", async () => {
    connectFakeHost({ "GET /api/settings/editors": { body: { editors: [{ id: "vscode", name: "Visual Studio Code" }] } } });
    render(<ExecutableSettings />);

    const editor = await screen.findByLabelText("Editor");
    const wrapper = editor.parentElement;
    expect(wrapper).toHaveClass("w-[220px]");
    expect(wrapper?.querySelector("svg.lucide-chevron-down")).not.toBeNull();
    expect(editor).toHaveClass("appearance-none");
  });

  it("editor_should_show_a_stored_custom_command", async () => {
    settingsStore.set(settings({ editor: "nvim-qt {path}" }));
    connectFakeHost({ "GET /api/settings/editors": { body: { editors: [] } } });
    render(<ExecutableSettings />);

    expect(await screen.findByLabelText("Custom editor command")).toHaveValue("nvim-qt {path}");
  });

  it("editor_should_save_a_custom_command_on_blur_without_a_save_button", async () => {
    const fetcher = connectFakeHost({
      "GET /api/settings/editors": { body: { editors: [] } },
      "PUT /api/settings": (init) => ({ body: settings(JSON.parse(String(init?.body))) })
    });
    render(<ExecutableSettings />);

    await userEvent.selectOptions(await screen.findByLabelText("Editor"), "custom");
    const command = screen.getByLabelText("Custom editor command");
    fireEvent.change(command, { target: { value: "zed --wait {path}" } });
    fireEvent.blur(command);

    await vi.waitFor(() => expect(putCalls(fetcher)).toHaveLength(1));
    expect(JSON.parse(String((putCalls(fetcher)[0][1] as RequestInit).body))).toMatchObject({ editor: "zed --wait {path}" });
    expect(screen.queryByRole("button", { name: "Save" })).not.toBeInTheDocument();
  });
});
