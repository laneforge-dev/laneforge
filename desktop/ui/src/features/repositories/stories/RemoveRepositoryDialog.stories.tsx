import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect } from "storybook/test";
import { RemoveRepositoryDialog } from "../../../components/repositories/RemoveRepositoryDialog";
import { alertDialog, dialogApi, dialogParameters, SeededDialog } from "./repositoryDialogStoryData";

const meta = {
  title: "App/Repositories/Dialogs/Remove repository",
  component: RemoveRepositoryDialog,
  parameters: dialogParameters("Remove repository, opened from the repository menu or Settings · Repositories."),
  args: { repository: dialogApi, onClose: () => undefined }
} satisfies Meta<typeof RemoveRepositoryDialog>;

export default meta;
type Story = StoryObj<typeof meta>;

export const RemoveRepository: Story = {
  render: () => (
    <SeededDialog scenario={{}}>
      <RemoveRepositoryDialog repository={dialogApi} onClose={() => undefined} />
    </SeededDialog>
  ),
  play: async ({ canvasElement }) => {
    const dialog = await alertDialog(canvasElement, "Remove api-gateway?");
    await expect(dialog.getByRole("button", { name: "Remove repository" })).toBeVisible();
  }
};

export const RemoveRepositoryLight: Story = { ...RemoveRepository, globals: { theme: "light" } };
