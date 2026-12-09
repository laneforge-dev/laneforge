import { act, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it } from "vitest";
import { connectFakeHost } from "../../test/fakeHost";
import { initialPluginsState, pluginsStore, resetPluginAnnouncement } from "../plugins/pluginsStore";
import { openSettings, requestedSettingsTabStore } from "./settingsNavigation";
import { SettingsView } from "./SettingsView";

describe("SettingsView", () => {
  beforeEach(() => {
    pluginsStore.set(initialPluginsState);
    resetPluginAnnouncement();
    requestedSettingsTabStore.set(null);
    connectFakeHost({ "GET /api/plugins": { body: { plugins: [] } } });
  });

  it("open_should_start_on_requested_tab", () => {
    openSettings("plugins");

    render(<SettingsView />);

    expect(screen.getByRole("heading", { name: "Plugins" })).toBeInTheDocument();
  });

  it("open_should_switch_tab_when_settings_is_already_shown", () => {
    render(<SettingsView />);
    expect(screen.getByRole("heading", { name: "Workspace" })).toBeInTheDocument();

    act(() => openSettings("plugins"));

    expect(screen.getByRole("heading", { name: "Plugins" })).toBeInTheDocument();
  });
});
