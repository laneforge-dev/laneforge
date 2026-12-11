import { beforeEach, describe, expect, it, vi } from "vitest";
import type { PluginStatus } from "../../api/types/plugins";
import { handleServerEvent } from "../../state/serverEventBridge";
import { connectFakeHost } from "../../test/fakeHost";
import { initialPluginsState, loadPlugins, pluginsStore, recheckPlugins, resetPluginAnnouncement } from "./pluginsStore";

const toast = vi.hoisted(() => ({ warning: vi.fn(), dismiss: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

function plugins(claude: PluginStatus, codex: PluginStatus) {
  return {
    plugins: [
      { vendor: "ClaudeCode" as const, status: claude },
      { vendor: "Codex" as const, status: codex }
    ]
  };
}

describe("pluginsStore", () => {
  beforeEach(() => {
    pluginsStore.set(initialPluginsState);
    resetPluginAnnouncement();
    toast.warning.mockReset();
    toast.dismiss.mockReset();
  });

  it("load_should_toast_once_with_every_vendor_problem", async () => {
    connectFakeHost({ "GET /api/plugins": { body: plugins("NotInstalled", "HooksUntrusted") } });

    await loadPlugins();
    await loadPlugins();

    expect(toast.warning).toHaveBeenCalledTimes(1);
    const [title, options] = toast.warning.mock.calls[0] as [string, { description: string; duration: number }];
    expect(title).toBe("Laneforge plugin needs attention");
    expect(options.description).toBe(
      "Claude Code: plugin not installed.\nCodex: plugin hooks not trusted.\nTerminal sessions stay view only until fixed."
    );
    expect(options.duration).toBe(Infinity);
  });

  it("load_should_toast_only_the_vendor_with_a_problem", async () => {
    connectFakeHost({ "GET /api/plugins": { body: plugins("Installed", "NotInstalled") } });

    await loadPlugins();

    const [, options] = toast.warning.mock.calls[0] as [string, { description: string }];
    expect(options.description).toBe("Codex: plugin not installed.\nTerminal sessions stay view only until fixed.");
  });

  it.each([
    ["Installed", "Installed"],
    ["CliMissing", "CheckFailed"]
  ] as const)("load_should_not_toast_when_status_is_%s_and_%s", async (claude, codex) => {
    connectFakeHost({ "GET /api/plugins": { body: plugins(claude, codex) } });

    await loadPlugins();

    expect(toast.warning).not.toHaveBeenCalled();
    expect(pluginsStore.get().plugins.map((plugin) => plugin.status)).toEqual([claude, codex]);
  });

  it("server_event_should_toast_when_startup_check_finishes_after_load", async () => {
    connectFakeHost({ "GET /api/plugins": { body: plugins("Checking", "Checking") } });

    await loadPlugins();
    expect(toast.warning).not.toHaveBeenCalled();
    handleServerEvent({ type: "plugins.updated", data: JSON.stringify(plugins("NotInstalled", "Installed")) });

    expect(toast.warning).toHaveBeenCalledTimes(1);
    expect(pluginsStore.get().plugins[0].status).toBe("NotInstalled");
  });

  it("recheck_should_store_result_without_toasting_again", async () => {
    connectFakeHost({
      "GET /api/plugins": { body: plugins("NotInstalled", "Installed") },
      "POST /api/plugins/recheck": { body: plugins("Installed", "HooksUntrusted") }
    });

    await loadPlugins();
    await recheckPlugins();

    expect(toast.warning).toHaveBeenCalledTimes(1);
    expect(pluginsStore.get().plugins.map((plugin) => plugin.status)).toEqual(["Installed", "HooksUntrusted"]);
    expect(pluginsStore.get().rechecking).toBe(false);
  });

  it("recheck_should_dismiss_the_warning_when_every_plugin_is_healthy", async () => {
    connectFakeHost({
      "GET /api/plugins": { body: plugins("NotInstalled", "Installed") },
      "POST /api/plugins/recheck": { body: plugins("Installed", "Installed") }
    });

    await loadPlugins();
    await recheckPlugins();

    expect(toast.dismiss).toHaveBeenCalledWith("plugin-status");
  });
});
