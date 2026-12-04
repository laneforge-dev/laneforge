import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi, type Mock } from "vitest";
import type { AgentTools } from "../../api/types/settings";
import { settingsStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { ExecutableSettings } from "./ExecutableSettings";

const toolsRoute = "GET /api/settings/tools";

function tools(overrides: Partial<AgentTools> = {}): { body: AgentTools } {
  return { body: { claudePath: "/bin/claude", codexPath: "/opt/homebrew/bin/codex", codexLogin: "LoggedIn", ...overrides } };
}

function putCalls(fetcher: Mock) {
  return fetcher.mock.calls.filter(([, init]) => (init as RequestInit | undefined)?.method === "PUT");
}

describe("ExecutableSettings", () => {
  beforeEach(() => settingsStore.set({ defaultMode: "acceptEdits", claudePath: "/bin/claude", codexPath: null }));

  it("render_should_fill_fields_from_stored_settings", () => {
    connectFakeHost({ [toolsRoute]: tools() });
    render(<ExecutableSettings />);

    expect(screen.getByLabelText("Claude Code executable")).toHaveValue("/bin/claude");
    expect(screen.getByLabelText("Codex executable")).toHaveValue("");
  });

  it("render_should_show_detected_path_when_field_is_empty", async () => {
    connectFakeHost({ [toolsRoute]: tools() });
    render(<ExecutableSettings />);

    expect(screen.getByText("Looking for codex…")).toBeInTheDocument();
    expect(await screen.findByText("/opt/homebrew/bin/codex")).toBeInTheDocument();
    expect(screen.getByText("Custom path")).toBeInTheDocument();
  });

  it("render_should_show_not_found_hint_when_tool_is_missing", async () => {
    connectFakeHost({ [toolsRoute]: tools({ codexPath: null, codexLogin: "Unknown" }) });
    render(<ExecutableSettings />);

    expect(await screen.findByText("Not found. Install codex or choose its path.")).toBeInTheDocument();
    expect(screen.queryByText("Codex account")).not.toBeInTheDocument();
  });

  it("render_should_fall_back_to_auto_detect_text_when_tools_request_fails", async () => {
    connectFakeHost({ [toolsRoute]: { status: 500, body: { title: "Boom" } } });
    render(<ExecutableSettings />);

    expect(await screen.findByText("Laneforge looks for codex automatically")).toBeInTheDocument();
  });

  it("render_should_show_login_hint_when_codex_is_not_logged_in", async () => {
    connectFakeHost({ [toolsRoute]: tools({ codexLogin: "NotLoggedIn" }) });
    render(<ExecutableSettings />);

    expect(await screen.findByText("Codex account")).toBeInTheDocument();
    expect(screen.getByText("codex login")).toBeInTheDocument();
    expect(screen.getByText(/Codex isn't logged in/)).toBeInTheDocument();
  });

  it("render_should_hide_login_hint_when_codex_is_logged_in", async () => {
    connectFakeHost({ [toolsRoute]: tools({ codexLogin: "LoggedIn" }) });
    render(<ExecutableSettings />);

    expect(await screen.findByText("/opt/homebrew/bin/codex")).toBeInTheDocument();
    expect(screen.queryByText("Codex account")).not.toBeInTheDocument();
  });

  it("copy_command_should_write_codex_login_to_clipboard", async () => {
    connectFakeHost({ [toolsRoute]: tools({ codexLogin: "NotLoggedIn" }) });
    const user = userEvent.setup();
    const writeText = vi.spyOn(navigator.clipboard, "writeText");
    render(<ExecutableSettings />);

    await user.click(await screen.findByRole("button", { name: "Copy command" }));

    expect(writeText).toHaveBeenCalledWith("codex login");
    await expect(navigator.clipboard.readText()).resolves.toBe("codex login");
  });

  it("check_again_should_hide_login_hint_when_codex_is_now_logged_in", async () => {
    let login: AgentTools["codexLogin"] = "NotLoggedIn";
    const fetcher = connectFakeHost({ [toolsRoute]: () => tools({ codexLogin: login }) });
    render(<ExecutableSettings />);

    const button = await screen.findByRole("button", { name: "Check again" });
    login = "LoggedIn";
    await userEvent.click(button);

    await expect.poll(() => screen.queryByText("Codex account")).toBeNull();
    expect(fetcher.mock.calls.filter(([url]) => String(url).endsWith("/api/settings/tools"))).toHaveLength(2);
  });

  it("blur_should_show_field_error_when_host_rejects_path", async () => {
    connectFakeHost({
      [toolsRoute]: tools(),
      "PUT /api/settings": {
        status: 400,
        body: { title: "Validation failed", errorCode: "Validation.Failed", errors: { CodexPath: ["Codex path must be an absolute path to an existing file."] } }
      }
    });
    render(<ExecutableSettings />);

    await userEvent.type(screen.getByLabelText("Codex executable"), "codex");
    await userEvent.tab();

    expect(await screen.findByText("Codex path must be an absolute path to an existing file.")).toBeInTheDocument();
  });

  it("blur_should_save_empty_path_as_null", async () => {
    const fetcher = connectFakeHost({
      [toolsRoute]: tools(),
      "PUT /api/settings": { body: { defaultMode: "acceptEdits", claudePath: null, codexPath: null } }
    });
    render(<ExecutableSettings />);

    await userEvent.clear(screen.getByLabelText("Claude Code executable"));
    await userEvent.tab();

    expect(JSON.parse(String(putCalls(fetcher)[0][1]?.body))).toEqual({ defaultMode: "acceptEdits", claudePath: null, codexPath: null });
    expect(settingsStore.get()?.claudePath).toBeNull();
  });

  it("blur_should_not_save_when_path_is_unchanged", async () => {
    const fetcher = connectFakeHost({ [toolsRoute]: tools() });
    render(<ExecutableSettings />);

    await userEvent.click(screen.getByLabelText("Claude Code executable"));
    await userEvent.tab();

    expect(putCalls(fetcher)).toHaveLength(0);
  });
});
