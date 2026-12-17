import { act, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it } from "vitest";
import { connectFakeHost } from "../../test/fakeHost";
import { openSettings, requestedSettingsTabStore } from "./settingsNavigation";
import { SettingsView } from "./SettingsView";

describe("SettingsView", () => {
  beforeEach(() => {
    requestedSettingsTabStore.set(null);
    connectFakeHost({});
  });

  it("open_should_start_on_requested_tab", () => {
    openSettings("agents");

    render(<SettingsView />);

    expect(screen.getByRole("heading", { name: "Agents" })).toBeInTheDocument();
  });

  it("open_should_switch_tab_when_settings_is_already_shown", () => {
    render(<SettingsView />);
    expect(screen.getByRole("heading", { name: "Workspace" })).toBeInTheDocument();

    act(() => openSettings("agents"));

    expect(screen.getByRole("heading", { name: "Agents" })).toBeInTheDocument();
  });
});
