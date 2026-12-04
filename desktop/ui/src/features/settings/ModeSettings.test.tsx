import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it } from "vitest";
import { settingsStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { ModeSettings } from "./ModeSettings";

describe("ModeSettings", () => {
  beforeEach(() => settingsStore.set({ defaultMode: "acceptEdits", claudePath: null, codexPath: null }));

  it("render_should_check_stored_mode", () => {
    connectFakeHost({});
    render(<ModeSettings />);

    expect(screen.getByLabelText("Permission mode")).toHaveValue("acceptEdits");
  });

  it("click_should_save_new_mode_immediately", async () => {
    const fetcher = connectFakeHost({
      "PUT /api/settings": { body: { defaultMode: "plan", claudePath: null, codexPath: null } }
    });
    render(<ModeSettings />);

    await userEvent.selectOptions(screen.getByLabelText("Permission mode"), "plan");

    expect(JSON.parse(String(fetcher.mock.calls[0][1]?.body))).toEqual({ defaultMode: "plan", claudePath: null, codexPath: null });
    expect(settingsStore.get()?.defaultMode).toBe("plan");
  });
});
