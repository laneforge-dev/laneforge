import { act, fireEvent, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it } from "vitest";
import { paneHiddenStore, resetSidebars } from "../../state/sidebar";
import { connectFakeHost } from "../../test/fakeHost";
import { agentCatalog, catalogAgent, codexAgent, settings } from "../../test/fixtures";
import { settingsStore } from "../../state/stores";
import { agentCatalogStore, initialAgentCatalogState } from "../../domain/agentCatalog/agentCatalogStore";
import { openSettings, requestedSettingsTabStore } from "../../domain/settings/settingsNavigation";
import { SettingsView } from "./SettingsView";

describe("SettingsView", () => {
  beforeEach(() => {
    requestedSettingsTabStore.set(null);
    connectFakeHost({});
  });

  it("render_should_start_on_general", () => {
    render(<SettingsView />);

    expect(screen.getByRole("heading", { level: 2, name: "General" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "General" })).toHaveAttribute("aria-current", "page");
    expect(screen.queryByRole("heading", { level: 2, name: "Appearance" })).not.toBeInTheDocument();
  });

  it("open_should_start_on_requested_tab", () => {
    openSettings("agents");

    render(<SettingsView />);

    expect(screen.getByRole("heading", { level: 2, name: "Agents" })).toBeInTheDocument();
  });

  it("open_should_switch_page_when_settings_is_already_shown", () => {
    render(<SettingsView />);

    act(() => openSettings("agent-defaults"));

    expect(screen.getByRole("heading", { level: 2, name: "Agent defaults" })).toBeInTheDocument();
    expect(screen.queryByRole("heading", { level: 2, name: "General" })).not.toBeInTheDocument();
  });

  it("nav_should_switch_pages", async () => {
    render(<SettingsView />);

    await userEvent.click(screen.getByRole("button", { name: "Appearance" }));

    expect(screen.getByRole("heading", { level: 2, name: "Appearance" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Appearance" })).toHaveAttribute("aria-current", "page");
    expect(screen.getByRole("button", { name: "General" })).not.toHaveAttribute("aria-current");
  });

  it("nav_should_keep_the_page_in_the_url_and_open_it_from_there", async () => {
    window.location.hash = "#/settings";
    const view = render(<SettingsView />);

    await userEvent.click(screen.getByRole("button", { name: "Tools" }));
    expect(window.location.hash).toBe("#/settings/tools");

    view.unmount();
    render(<SettingsView />);
    expect(screen.getByRole("heading", { level: 2, name: "Tools" })).toBeInTheDocument();
  });

  it("nav_should_show_the_agent_issue_count", () => {
    agentCatalogStore.set({
      ...initialAgentCatalogState,
      loaded: true,
      catalog: agentCatalog({ agents: [catalogAgent({ hooks: { status: "Outdated", message: null } }), codexAgent({ hooks: { status: "NotInstalled", message: null } })] })
    });
    render(<SettingsView />);

    expect(screen.getByRole("button", { name: "Agents" })).toHaveAccessibleDescription(/^2 issues\. /);
  });

  it("nav_should_mark_pages_with_unsaved_changes", async () => {
    settingsStore.set(settings({ editor: "nvim-qt {path}" }));
    connectFakeHost({ "GET /api/settings/editors": { body: { editors: [] } } });
    render(<SettingsView />);
    await userEvent.click(screen.getByRole("button", { name: "Tools" }));

    fireEvent.change(await screen.findByLabelText("Custom editor command"), { target: { value: "code {path}" } });

    expect(screen.getByRole("button", { name: "Tools" })).toHaveAccessibleDescription("Unsaved changes");
    expect(screen.getByRole("button", { name: "General" })).not.toHaveAccessibleDescription();
  });

  it("search_should_show_matching_sections_across_pages_with_their_page", async () => {
    render(<SettingsView />);

    await userEvent.type(screen.getByRole("textbox", { name: "Search settings" }), "hex");

    expect(screen.getByRole("heading", { level: 2, name: "Preferences · Appearance" })).toBeInTheDocument();
    expect(screen.getByRole("heading", { level: 3, name: "Accent color" })).toBeInTheDocument();
    expect(screen.queryByRole("heading", { level: 2, name: "General" })).not.toBeInTheDocument();
  });

  it("search_should_show_an_empty_state_that_clears", async () => {
    render(<SettingsView />);

    await userEvent.type(screen.getByRole("textbox", { name: "Search settings" }), "zzzz");
    expect(screen.getByText("No settings match “zzzz”.")).toBeInTheDocument();

    const clear = screen.getAllByRole("button", { name: "Clear search" });
    await userEvent.click(clear[clear.length - 1]);

    expect(screen.getByRole("textbox", { name: "Search settings" })).toHaveValue("");
    expect(screen.getByRole("heading", { level: 2, name: "General" })).toBeInTheDocument();
  });

  it("slash_should_focus_search", async () => {
    render(<SettingsView />);

    await userEvent.keyboard("/");

    expect(screen.getByRole("textbox", { name: "Search settings" })).toHaveFocus();
  });

  describe("collapsed", () => {
    function strip() {
      return within(screen.getByRole("group", { name: "Settings sections, collapsed" }));
    }

    beforeEach(() => paneHiddenStore.set(true));
    afterEach(() => resetSidebars({ narrow: false }));

    it("shows_one_icon_per_page_and_keeps_the_list_inert", () => {
      render(<SettingsView />);

      expect(screen.queryByRole("navigation", { name: "Settings sections" })).not.toBeInTheDocument();
      expect(screen.getByRole("navigation", { name: "Settings sections", hidden: true }).closest("[inert]")).not.toBeNull();
      const buttons = strip().getAllByRole("button").map((button) => button.getAttribute("aria-label"));
      expect(buttons).toEqual(["Search settings", "General", "Repositories", "Agent defaults", "Agents", "Tools", "Appearance"]);
      expect(strip().getByRole("button", { name: "General" })).toHaveAttribute("aria-current", "page");
    });

    it("switches_pages_and_stays_collapsed", async () => {
      render(<SettingsView />);

      await userEvent.click(strip().getByRole("button", { name: "Appearance" }));

      expect(screen.getByRole("heading", { level: 2, name: "Appearance" })).toBeInTheDocument();
      expect(strip().getByRole("button", { name: "Appearance" })).toHaveAttribute("aria-current", "page");
      expect(paneHiddenStore.get()).toBe(true);
    });

    it("opens_the_search_in_a_flyout_and_keeps_the_pane_collapsed", async () => {
      render(<SettingsView />);

      await userEvent.click(strip().getByRole("button", { name: "Search settings" }));

      expect(paneHiddenStore.get()).toBe(true);
      expect(await screen.findByRole("dialog", { name: "Search settings" })).toContainElement(document.activeElement as HTMLElement);
      expect(document.activeElement).toHaveAttribute("type", "text");
    });

    it("slash_opens_the_search_flyout", async () => {
      render(<SettingsView />);

      await userEvent.keyboard("/");

      expect(paneHiddenStore.get()).toBe(true);
      expect(await screen.findByRole("dialog", { name: "Search settings" })).toContainElement(document.activeElement as HTMLElement);
    });
  });
});
