import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect } from "storybook/test";
import { InitializeGitDialog } from "../InitializeGitDialog";
import { alertDialog, dialogParameters, SeededDialog } from "./repositoryDialogStoryData";

const meta = {
  title: "App/Repositories/Dialogs/Initialize Git",
  component: InitializeGitDialog,
  parameters: dialogParameters("Initialize Git, opened when sessions are imported from a folder that is not a Git repository yet.")
} satisfies Meta<typeof InitializeGitDialog>;

export default meta;
type Story = StoryObj<typeof meta>;

export const InitializeGit: Story = {
  render: () => (
    <SeededDialog scenario={{ ui: { initializeGit: { path: "/Users/dev/notes", importKeys: [{ agentId: "claude-code", externalSessionId: "c-3" }] } } }}>
      <InitializeGitDialog />
    </SeededDialog>
  ),
  play: async ({ canvasElement }) => {
    const dialog = await alertDialog(canvasElement, "Initialize Git here?");
    await expect(dialog.getByText("git init")).toBeVisible();
    await expect(dialog.getByRole("button", { name: "Initialize Git" })).toBeVisible();
  }
};

export const InitializeGitLight: Story = { ...InitializeGit, globals: { theme: "light" } };
