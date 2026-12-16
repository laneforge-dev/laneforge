import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { PluginStatus } from "../../api/types/plugins";
import { connectFakeHost } from "../../test/fakeHost";
import { initialPluginsState, pluginsStore, resetPluginAnnouncement } from "../plugins/pluginsStore";
import { PluginSettings } from "./PluginSettings";

const toast = vi.hoisted(() => ({ success: vi.fn(), error: vi.fn(), warning: vi.fn(), dismiss: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

function plugins(claude: PluginStatus, codex: PluginStatus) {
  return {
    body: {
      plugins: [
        { vendor: "ClaudeCode", status: claude },
        { vendor: "Codex", status: codex }
      ]
    }
  };
}

describe("PluginSettings", () => {
  beforeEach(() => {
    pluginsStore.set(initialPluginsState);
    resetPluginAnnouncement();
    vi.clearAllMocks();
  });

  it("render_should_show_installed_status_without_fix_buttons", async () => {
    connectFakeHost({ "GET /api/plugins": plugins("Installed", "Installed") });

    render(<PluginSettings />);

    expect(await screen.findAllByText("Installed")).toHaveLength(2);
    expect(screen.queryByRole("button", { name: "Install plugin" })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Trust hooks" })).not.toBeInTheDocument();
  });

  it("render_should_offer_install_and_trust_for_missing_plugin_and_untrusted_hooks", async () => {
    connectFakeHost({ "GET /api/plugins": plugins("NotInstalled", "HooksUntrusted") });

    render(<PluginSettings />);

    expect(await screen.findByText("Not installed")).toBeInTheDocument();
    expect(screen.getByText("Hooks not trusted")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Install plugin" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Trust hooks" })).toBeInTheDocument();
  });

  it("render_should_explain_missing_cli_and_failed_check", async () => {
    connectFakeHost({ "GET /api/plugins": plugins("CliMissing", "CheckFailed") });

    render(<PluginSettings />);

    expect(await screen.findByText("CLI not found")).toBeInTheDocument();
    expect(screen.getByText("Claude Code was not found. Set its path under Tools.")).toBeInTheDocument();
    expect(screen.getByText("Could not check")).toBeInTheDocument();
  });

  it("install_should_send_vendor_and_show_new_status", async () => {
    const install = vi.fn((body: unknown) => body);
    connectFakeHost({
      "GET /api/plugins": plugins("NotInstalled", "Installed"),
      "POST /api/plugins/install": (init) => {
        install(JSON.parse(String(init?.body)));
        return plugins("Installed", "Installed");
      }
    });

    render(<PluginSettings />);
    await userEvent.click(await screen.findByRole("button", { name: "Install plugin" }));

    expect(await screen.findAllByText("Installed")).toHaveLength(2);
    expect(install).toHaveBeenCalledWith({ vendor: "ClaudeCode" });
    expect(toast.success).toHaveBeenCalledWith("Laneforge plugin for Claude Code is ready. New terminal sessions connect.");
  });

  it("install_should_show_host_error_when_install_fails", async () => {
    connectFakeHost({
      "GET /api/plugins": plugins("Installed", "HooksUntrusted"),
      "POST /api/plugins/install": {
        status: 502,
        body: { title: "Plugin could not be installed", detail: "The plugin files are missing.", errorCode: "Plugin.InstallFailed" }
      }
    });

    render(<PluginSettings />);
    await userEvent.click(await screen.findByRole("button", { name: "Trust hooks" }));

    await waitFor(() => expect(toast.error).toHaveBeenCalledWith("The plugin files are missing."));
    expect(screen.getByRole("button", { name: "Trust hooks" })).toBeEnabled();
  });

  it("remove_should_explain_consequences_and_do_nothing_when_cancelled", async () => {
    const remove = vi.fn();
    connectFakeHost({
      "GET /api/plugins": plugins("Installed", "Installed"),
      "POST /api/plugins/remove": () => {
        remove();
        return plugins("NotInstalled", "Installed");
      }
    });

    render(<PluginSettings />);
    await userEvent.click((await screen.findAllByRole("button", { name: "Remove" }))[1]);

    const dialog = await screen.findByRole("alertdialog");
    expect(within(dialog).getByText("Remove the Laneforge plugin for Codex?")).toBeInTheDocument();
    expect(within(dialog).getByText("New Codex sessions you start in a terminal no longer connect to Laneforge.")).toBeInTheDocument();
    expect(within(dialog).getByText("Codex stops trusting the Laneforge hooks.")).toBeInTheDocument();
    await userEvent.click(within(dialog).getByRole("button", { name: "Cancel" }));

    expect(remove).not.toHaveBeenCalled();
  });

  it("remove_should_send_vendor_and_show_new_status_when_confirmed", async () => {
    const remove = vi.fn((body: unknown) => body);
    connectFakeHost({
      "GET /api/plugins": plugins("Installed", "Installed"),
      "POST /api/plugins/remove": (init) => {
        remove(JSON.parse(String(init?.body)));
        return plugins("NotInstalled", "Installed");
      }
    });

    render(<PluginSettings />);
    await userEvent.click((await screen.findAllByRole("button", { name: "Remove" }))[0]);
    const dialog = await screen.findByRole("alertdialog");
    expect(within(dialog).queryByText("Codex stops trusting the Laneforge hooks.")).not.toBeInTheDocument();
    await userEvent.click(within(dialog).getByRole("button", { name: "Remove plugin" }));

    expect(await screen.findByText("Not installed")).toBeInTheDocument();
    expect(remove).toHaveBeenCalledWith({ vendor: "ClaudeCode" });
    expect(toast.success).toHaveBeenCalledWith("Removed the Laneforge plugin for Claude Code.");
  });

  it("recheck_should_show_new_status", async () => {
    connectFakeHost({
      "GET /api/plugins": plugins("NotInstalled", "Installed"),
      "POST /api/plugins/recheck": plugins("Installed", "Installed")
    });

    render(<PluginSettings />);
    await screen.findByText("Not installed");
    await userEvent.click(screen.getByRole("button", { name: "Recheck" }));

    expect(await screen.findAllByText("Installed")).toHaveLength(2);
    expect(screen.queryByText("Not installed")).not.toBeInTheDocument();
  });
});
