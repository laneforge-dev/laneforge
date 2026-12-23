import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, waitFor, within } from "storybook/test";
import type { DiscoverRepositoriesResponse } from "../../../api/types/repositories";
import { ScanFolderDialog } from "../ScanFolderDialog";
import { dialogIn, dialogParameters, discovered, never, SeededDialog } from "./repositoryDialogStoryData";

const meta = {
  title: "App/Repositories/Dialogs/Scan folder",
  component: ScanFolderDialog,
  parameters: dialogParameters("Scan a folder for Git repositories and add the ones you pick, opened from Add repository.")
} satisfies Meta<typeof ScanFolderDialog>;

export default meta;
type Story = StoryObj<typeof meta>;

function scanStory(discover: () => Promise<DiscoverRepositoriesResponse>) {
  return () => (
    <SeededDialog scenario={{ ui: { scanFolder: { path: "/Users/dev/code" } }, client: { discoverRepositories: discover } }}>
      <ScanFolderDialog />
    </SeededDialog>
  );
}

export const ScanFolder: Story = {
  render: scanStory(async () => discovered),
  play: async ({ canvasElement }) => {
    const dialog = within(await dialogIn(canvasElement, "Scan a folder for repositories"));
    await expect(await dialog.findByText("billing")).toBeVisible();
    await expect(dialog.getByText("Added")).toBeVisible();
    await expect(dialog.getByRole("checkbox", { name: /billing/ })).toBeChecked();
    await expect(dialog.getByRole("button", { name: /^Add \d+ repositor/ })).toBeEnabled();
    await waitFor(() => expect(dialog.getByRole("searchbox", { name: "Search repositories" })).toHaveFocus());
  }
};

export const ScanFolderLight: Story = { ...ScanFolder, globals: { theme: "light" } };

export const ScanFolderScanning: Story = {
  render: scanStory(never),
  play: async ({ canvasElement }) => {
    const dialog = within(await dialogIn(canvasElement, "Scan a folder for repositories"));
    await expect(await dialog.findByText("Scanning code…")).toBeVisible();
    await expect(dialog.getByRole("button", { name: "Cancel scan" })).toBeVisible();
  }
};

export const ScanFolderFailed: Story = {
  render: scanStory(async () => {
    throw new Error("offline");
  }),
  play: async ({ canvasElement }) => {
    const dialog = within(await dialogIn(canvasElement, "Scan a folder for repositories"));
    await expect(await dialog.findByText("The folder could not be scanned.")).toBeVisible();
  }
};

export const ScanFolderFailedLight: Story = { ...ScanFolderFailed, globals: { theme: "light" } };
