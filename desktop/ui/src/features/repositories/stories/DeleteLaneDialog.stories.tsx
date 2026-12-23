import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect } from "storybook/test";
import type { LaneDeletionPreview } from "../../../api/types/laneDeletions";
import { DeleteLaneDialog } from "../lanes/DeleteLaneDialog";
import { alertDialog, deletion, dialogApi, dialogParameters, never, SeededDialog } from "./repositoryDialogStoryData";

const meta = {
  title: "App/Repositories/Dialogs/Delete lane",
  component: DeleteLaneDialog,
  parameters: dialogParameters("Delete lane, opened from a lane row, the lane menu or the command menu. It lists the worktree, branch and agent runs it removes."),
  args: { lane: { repositoryId: dialogApi.id, id: "lane-oauth-refresh", label: "oauth-refresh" }, onClose: () => undefined }
} satisfies Meta<typeof DeleteLaneDialog>;

export default meta;
type Story = StoryObj<typeof meta>;

const oauthLane = { repositoryId: dialogApi.id, id: "lane-oauth-refresh", label: "oauth-refresh" };

function deleteLaneStory(preview: () => Promise<LaneDeletionPreview>) {
  return () => (
    <SeededDialog scenario={{ client: { getLaneDeletion: preview } }}>
      <DeleteLaneDialog lane={oauthLane} onClose={() => undefined} />
    </SeededDialog>
  );
}

export const DeleteLane: Story = {
  render: deleteLaneStory(async () => deletion),
  play: async ({ canvasElement }) => {
    const dialog = await alertDialog(canvasElement, "Delete oauth-refresh?");
    await expect(await dialog.findByText("lf/oauth-refresh")).toBeVisible();
    await expect(dialog.getByRole("button", { name: "Delete lane" })).toBeEnabled();
  }
};

export const DeleteLaneLight: Story = { ...DeleteLane, globals: { theme: "light" } };

export const DeleteLaneRunning: Story = {
  render: deleteLaneStory(async () => ({ ...deletion, runs: deletion.runs.map((run, index) => ({ ...run, running: index === 0 })) })),
  play: async ({ canvasElement }) => {
    const dialog = await alertDialog(canvasElement, "Delete oauth-refresh?");
    await expect(await dialog.findByRole("button", { name: "Delete lane when finished" })).toBeEnabled();
  }
};

export const DeleteLaneRunningLight: Story = { ...DeleteLaneRunning, globals: { theme: "light" } };

export const DeleteLaneChecking: Story = {
  render: deleteLaneStory(never),
  play: async ({ canvasElement }) => {
    const dialog = await alertDialog(canvasElement, "Delete oauth-refresh?");
    await expect(dialog.getByText("Checking what this removes…")).toBeVisible();
    await expect(dialog.getByRole("button", { name: "Delete lane" })).toBeDisabled();
  }
};

export const DeleteLaneFailed: Story = {
  render: deleteLaneStory(async () => {
    throw new Error("offline");
  }),
  play: async ({ canvasElement }) => {
    const dialog = await alertDialog(canvasElement, "Delete oauth-refresh?");
    await expect(await dialog.findByRole("alert")).toHaveTextContent("The lane could not be read.");
  }
};

export const DeleteLaneFailedLight: Story = { ...DeleteLaneFailed, globals: { theme: "light" } };
