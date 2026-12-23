import { fireEvent, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi, type Mock } from "vitest";
import { agentCatalogStore, initialAgentCatalogState } from "../../domain/agentCatalog/agentCatalogStore";
import { settingsStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { agentCatalog, settings } from "../../test/fixtures";
import { EditorSettingsRow } from "./EditorSettingsRow";
import { ToolSettings } from "./ToolSettings";

function putCalls(fetcher: Mock) {
  return fetcher.mock.calls.filter(([, init]) => (init as RequestInit | undefined)?.method === "PUT");
}

describe("ToolSettings", () => {
  beforeEach(() => settingsStore.set(settings()));

  it("render_should_show_git_and_github_cards", () => {
    connectFakeHost({});
    render(<ToolSettings />);

    const git = within(screen.getByRole("region", { name: "Git" }));
    expect(git.getByText("2.50.0")).toBeInTheDocument();
    expect(git.getByText("/usr/bin/git")).toBeInTheDocument();
    expect(git.getByText("Ready")).toBeInTheDocument();
    const gitHub = within(screen.getByRole("region", { name: "GitHub CLI" }));
    expect(gitHub.getByText("octocat")).toBeInTheDocument();
    expect(gitHub.getByText("Ready")).toBeInTheDocument();
  });

  it("render_should_list_tool_problems", () => {
    const catalog = agentCatalog();
    agentCatalogStore.set({
      ...initialAgentCatalogState,
      loaded: true,
      catalog: {
        ...catalog,
        tools: {
          git: { ...catalog.tools.git, readiness: "TooOld", version: "2.30.0" },
          gitHub: { found: true, version: "2.80.0", signedIn: false, account: null }
        }
      }
    });
    connectFakeHost({});
    render(<ToolSettings />);

    expect(within(screen.getByRole("region", { name: "Git" })).getByText("Git 2.40.0 or newer is required.")).toBeInTheDocument();
    const gitHub = within(screen.getByRole("region", { name: "GitHub CLI" }));
    expect(gitHub.getByText("Needs attention")).toBeInTheDocument();
    expect(gitHub.getByText("GitHub CLI is not signed in")).toBeInTheDocument();
    expect(gitHub.getByText("Not signed in")).toBeInTheDocument();
  });

  it("editor_should_offer_detected_editors_and_save_a_choice", async () => {
    const fetcher = connectFakeHost({
      "GET /api/settings/editors": { body: { editors: [{ id: "vscode", name: "Visual Studio Code" }, { id: "zed", name: "Zed" }] } },
      "PUT /api/settings": (init) => ({ body: settings(JSON.parse(String(init?.body))) })
    });
    render(<EditorSettingsRow />);

    await userEvent.click(await screen.findByRole("combobox", { name: "Editor" }));
    expect(await screen.findByRole("option", { name: "Automatic (Visual Studio Code)" })).toBeInTheDocument();
    await userEvent.click(screen.getByRole("option", { name: "Zed" }));

    await vi.waitFor(() => expect(putCalls(fetcher)).toHaveLength(1));
    expect(JSON.parse(String((putCalls(fetcher)[0][1] as RequestInit).body))).toMatchObject({ editor: "zed" });
  });

  it("editor_should_show_a_stored_custom_command", async () => {
    settingsStore.set(settings({ editor: "nvim-qt {path}" }));
    connectFakeHost({ "GET /api/settings/editors": { body: { editors: [] } } });
    render(<EditorSettingsRow />);

    expect(await screen.findByLabelText("Custom editor command")).toHaveValue("nvim-qt {path}");
  });

  it("editor_should_mark_and_save_a_custom_command_on_blur", async () => {
    const fetcher = connectFakeHost({
      "GET /api/settings/editors": { body: { editors: [] } },
      "PUT /api/settings": (init) => ({ body: settings(JSON.parse(String(init?.body))) })
    });
    render(<EditorSettingsRow />);

    await userEvent.click(await screen.findByRole("combobox", { name: "Editor" }));
    await userEvent.click(await screen.findByRole("option", { name: "Custom command…" }));
    const command = screen.getByLabelText("Custom editor command");
    expect(command).toHaveAttribute("placeholder", "code --wait '{path}'");
    expect(screen.getByText("Use '{path}' for the folder or file; without it, the path is appended.")).toBeInTheDocument();
    fireEvent.change(command, { target: { value: "zed --wait {path}" } });
    expect(screen.getByRole("img", { name: "Unsaved change" })).toBeInTheDocument();
    fireEvent.blur(command);

    await vi.waitFor(() => expect(putCalls(fetcher)).toHaveLength(1));
    expect(JSON.parse(String((putCalls(fetcher)[0][1] as RequestInit).body))).toMatchObject({ editor: "zed --wait {path}" });
    await vi.waitFor(() => expect(screen.queryByRole("img", { name: "Unsaved change" })).not.toBeInTheDocument());
  });
});
