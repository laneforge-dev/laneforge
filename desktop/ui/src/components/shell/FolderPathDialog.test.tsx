import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { pickFolder } from "../../lib/pickFolder";
import { FolderPathDialog } from "./FolderPathDialog";

describe("FolderPathDialog", () => {
  it("asks_for_a_path_when_the_folder_picker_is_not_available", async () => {
    render(<FolderPathDialog />);

    const picked = pickFolder();
    await userEvent.type(await screen.findByRole("textbox", { name: "Absolute path of the repository" }), "  /code/web-app ");
    await userEvent.click(screen.getByRole("button", { name: "Continue" }));

    await expect(picked).resolves.toBe("/code/web-app");
    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
  });

  it("answers_nothing_when_cancelled_with_escape", async () => {
    render(<FolderPathDialog />);

    const picked = pickFolder();
    expect(await screen.findByRole("dialog", { name: "Add repository" })).toBeInTheDocument();
    await userEvent.keyboard("{Escape}");

    await expect(picked).resolves.toBeNull();
  });
});
