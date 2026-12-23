import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { settingsStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { settings } from "../../test/fixtures";
import { ModeSettings, SessionSettings } from "./ModeSettings";

const toast = vi.hoisted(() => ({ success: vi.fn(), error: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

describe("ModeSettings", () => {
  beforeEach(() => settingsStore.set(settings()));

  it("render_should_check_stored_mode", () => {
    connectFakeHost({});
    render(<ModeSettings />);

    expect(screen.getByRole("combobox", { name: "Permission mode" })).toHaveTextContent("Accept edits");
  });

  it("click_should_save_new_mode_immediately", async () => {
    const fetcher = connectFakeHost({
      "PUT /api/settings": { body: settings({ defaultMode: "plan" }) }
    });
    render(<ModeSettings />);

    await userEvent.click(screen.getByRole("combobox", { name: "Permission mode" }));
    await userEvent.click(await screen.findByRole("option", { name: "Plan only" }));

    expect(JSON.parse(String(fetcher.mock.calls[0][1]?.body))).toEqual({ defaultMode: "plan" });
    expect(settingsStore.get()?.defaultMode).toBe("plan");
    expect(screen.getByRole("combobox", { name: "Permission mode" })).toHaveTextContent("Plan only");
  });

  it("switch_should_save_without_a_toast", async () => {
    toast.success.mockClear();
    connectFakeHost({ "PUT /api/settings": { body: settings({ discoverSessions: true }) } });
    render(<SessionSettings />);

    await userEvent.click(screen.getByRole("switch", { name: "Discover sessions automatically" }));

    await vi.waitFor(() => expect(settingsStore.get()?.discoverSessions).toBe(true));
    expect(toast.success).not.toHaveBeenCalled();
  });
});
