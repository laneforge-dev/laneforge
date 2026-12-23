import { afterEach, describe, expect, it } from "vitest";
import { inertOutside } from "./inertOutside";

describe("inertOutside", () => {
  afterEach(() => {
    document.body.innerHTML = "";
  });

  it("blocks_portals_beside_the_root_until_released", async () => {
    const root = document.createElement("div");
    const dialog = document.createElement("div");
    const alreadyInert = document.createElement("div");
    alreadyInert.setAttribute("inert", "");
    document.body.append(root, dialog, alreadyInert);

    const release = inertOutside(root);
    const lateDialog = document.createElement("div");
    document.body.append(lateDialog);
    await Promise.resolve();

    expect(root).not.toHaveAttribute("inert");
    expect(dialog).toHaveAttribute("inert");
    expect(lateDialog).toHaveAttribute("inert");

    release();
    expect(dialog).not.toHaveAttribute("inert");
    expect(lateDialog).not.toHaveAttribute("inert");
    expect(alreadyInert).toHaveAttribute("inert");
  });
});
