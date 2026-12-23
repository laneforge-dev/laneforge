import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import type { Platform } from "../../lib/keys";
import { navigationStore } from "../../router/navigationService";
import { shortcutsDialogStore } from "../../state/shortcutsDialog";
import { uiStore } from "../../state/stores";
import { AppTopbar } from "./AppTopbar";

const appWindow = vi.hoisted(() => ({
  minimize: vi.fn(() => Promise.resolve()),
  toggleMaximize: vi.fn(() => Promise.resolve()),
  close: vi.fn(() => Promise.resolve()),
  isFullscreen: vi.fn(() => Promise.resolve(false)),
  isMaximized: vi.fn(() => Promise.resolve(false)),
  onResized: vi.fn(() => Promise.resolve(() => undefined))
}));

vi.mock("@tauri-apps/api/window", () => ({ getCurrentWindow: () => appWindow }));

function renderTopbar({ railCollapsed = false, onToggleRail = () => undefined, platform = "mac" as Platform, nativeWindow = false } = {}) {
  return render(
    <TooltipProvider>
      <AppTopbar railCollapsed={railCollapsed} onToggleRail={onToggleRail} platform={platform} nativeWindow={nativeWindow} />
    </TooltipProvider>
  );
}

describe("AppTopbar", () => {
  afterEach(() => {
    uiStore.set((current) => ({ ...current, commandMenuOpen: false }));
    shortcutsDialogStore.set(false);
    navigationStore.set({ entries: ["#/home"], index: 0 });
    vi.clearAllMocks();
  });

  it("toggles_the_main_sidebar", async () => {
    const onToggleRail = vi.fn();
    const view = renderTopbar({ onToggleRail });

    await userEvent.click(screen.getByRole("button", { name: "Collapse main sidebar" }));
    expect(onToggleRail).toHaveBeenCalledOnce();

    view.rerender(
      <TooltipProvider>
        <AppTopbar railCollapsed onToggleRail={onToggleRail} platform="mac" nativeWindow={false} />
      </TooltipProvider>
    );
    expect(screen.getByRole("button", { name: "Expand main sidebar" })).toHaveAttribute("aria-expanded", "false");
  });

  it("opens_the_command_menu_from_the_command_icon", async () => {
    renderTopbar();

    await userEvent.click(screen.getByRole("button", { name: "Search or run a command" }));

    expect(uiStore.get().commandMenuOpen).toBe(true);
  });

  it("steps_back_and_forward_through_the_history", async () => {
    navigationStore.set({ entries: ["#/home", "#/tasks"], index: 1 });
    renderTopbar();

    expect(screen.getByRole("button", { name: "Forward" })).toBeDisabled();
    await userEvent.click(screen.getByRole("button", { name: "Back" }));

    expect(navigationStore.get().index).toBe(0);
    expect(screen.getByRole("button", { name: "Back" })).toBeDisabled();
    await userEvent.click(screen.getByRole("button", { name: "Forward" }));
    expect(navigationStore.get().index).toBe(1);
  });

  it("opens_the_keyboard_shortcuts", async () => {
    renderTopbar();

    await userEvent.click(screen.getByRole("button", { name: "Keyboard shortcuts" }));

    expect(shortcutsDialogStore.get()).toBe(true);
  });

  it("holds_the_theme_toggle", () => {
    renderTopbar();

    expect(screen.getByRole("button", { name: /Use (light|dark) theme/ })).toBeInTheDocument();
  });

  it("leaves_room_for_the_mac_window_buttons_in_the_app", () => {
    renderTopbar({ platform: "mac", nativeWindow: true });

    const bar = document.querySelector("[data-slot=app-topbar]");
    expect(bar).toHaveClass("pl-[78px]");
    expect(bar).toHaveAttribute("data-tauri-drag-region");
    expect(screen.queryByRole("button", { name: "Minimize" })).not.toBeInTheDocument();
  });

  it("draws_its_own_window_controls_on_windows", async () => {
    renderTopbar({ platform: "windows", nativeWindow: true });

    await userEvent.click(screen.getByRole("button", { name: "Minimize" }));
    await userEvent.click(screen.getByRole("button", { name: "Maximize" }));
    await userEvent.click(screen.getByRole("button", { name: "Close" }));

    expect(appWindow.minimize).toHaveBeenCalledOnce();
    expect(appWindow.toggleMaximize).toHaveBeenCalledOnce();
    expect(appWindow.close).toHaveBeenCalledOnce();
  });

  it("shows_restore_while_maximized", async () => {
    appWindow.isMaximized.mockResolvedValue(true);
    renderTopbar({ platform: "windows", nativeWindow: true });

    expect(await screen.findByRole("button", { name: "Restore down" })).toBeInTheDocument();
  });

  it("keeps_window_controls_out_of_the_browser", () => {
    renderTopbar({ platform: "windows", nativeWindow: false });

    expect(screen.queryByRole("button", { name: "Minimize" })).not.toBeInTheDocument();
  });

  it("drops_the_room_for_the_mac_window_buttons_in_full_screen", async () => {
    vi.stubGlobal("__TAURI_INTERNALS__", {});
    appWindow.isFullscreen.mockResolvedValue(true);
    renderTopbar({ platform: "mac", nativeWindow: true });

    const bar = document.querySelector("[data-slot=app-topbar]");
    await vi.waitFor(() => expect(bar).not.toHaveClass("pl-[78px]"));
    expect(bar).toHaveClass("pl-2.5");
    appWindow.isFullscreen.mockResolvedValue(false);
    vi.unstubAllGlobals();
  });
});
