import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, within } from "storybook/test";
import { ApiError } from "../../../api/apiError";
import type { ScanSessionsResponse } from "../../../api/types/sessionImports";
import { ImportSessionsDialog } from "../ImportSessionsDialog";
import { ago, dialogApi, dialogIn, dialogParameters, minute, never, SeededDialog, sessionsScan } from "./repositoryDialogStoryData";

const meta = {
  title: "App/Repositories/Dialogs/Import sessions",
  component: ImportSessionsDialog,
  parameters: dialogParameters("Import existing Claude and Codex sessions, opened from the repository menu or the command menu.")
} satisfies Meta<typeof ImportSessionsDialog>;

export default meta;
type Story = StoryObj<typeof meta>;

function importStory(scan: () => Promise<ScanSessionsResponse>, repositoryId: string | null = null) {
  return () => (
    <SeededDialog
      scenario={{
        ui: { importSessions: { repositoryId } },
        client: {
          scanSessions: scan,
          getSessionImportDetails: async () => ({
            agentId: "claude-code",
            externalSessionId: "c-1",
            title: "Rate limit headers for public routes",
            firstPrompt: "Add X-RateLimit-Remaining and X-RateLimit-Reset to every public route.",
            messageCount: 42,
            model: "claude-sonnet-5-5",
            cwd: "/Users/dev/code/api-gateway",
            branch: "main",
            transcriptPath: "~/.claude/projects/-Users-dev-code-api-gateway/c-1.jsonl",
            lastActivityAt: ago(35 * minute),
            truncated: false
          })
        }
      }}
    >
      <ImportSessionsDialog />
    </SeededDialog>
  );
}

export const ImportSessions: Story = {
  render: importStory(async () => sessionsScan),
  play: async ({ canvasElement }) => {
    const dialog = within(await dialogIn(canvasElement, "Import sessions"));
    await expect(await dialog.findByText("Rate limit headers for public routes")).toBeVisible();
    await expect(dialog.getByText("Why does the webhook test time out on CI?")).toBeVisible();
  }
};

export const ImportSessionsLight: Story = { ...ImportSessions, globals: { theme: "light" } };

export const ImportSessionsDetails: Story = {
  render: importStory(async () => sessionsScan),
  play: async ({ canvasElement }) => {
    const dialog = within(await dialogIn(canvasElement, "Import sessions"));
    await userEvent.click(await dialog.findByRole("button", { name: "Show details for Rate limit headers for public routes" }));
    await expect(await dialog.findByText("claude-sonnet-5-5")).toBeVisible();
  }
};

export const ImportSessionsIntoRepository: Story = {
  render: importStory(async () => sessionsScan, dialogApi.id),
  play: async ({ canvasElement }) => {
    await expect(await dialogIn(canvasElement, "Import sessions into api-gateway")).toBeVisible();
  }
};

export const ImportSessionsLoading: Story = {
  render: importStory(never),
  play: async ({ canvasElement }) => {
    const dialog = within(await dialogIn(canvasElement, "Import sessions"));
    await expect(dialog.getByText("Looking for sessions…")).toBeVisible();
  }
};

export const ImportSessionsEmpty: Story = {
  render: importStory(async () => ({ folders: [] })),
  play: async ({ canvasElement }) => {
    const dialog = within(await dialogIn(canvasElement, "Import sessions"));
    await expect(await dialog.findByText("No sessions found.")).toBeVisible();
  }
};

export const ImportSessionsFailed: Story = {
  render: importStory(async () => {
    throw new ApiError(503, "Unavailable", "", "Host.Unavailable", {});
  }),
  play: async ({ canvasElement }) => {
    const dialog = within(await dialogIn(canvasElement, "Import sessions"));
    await expect(await dialog.findByRole("alert")).toBeVisible();
  }
};

export const ImportSessionsFailedLight: Story = { ...ImportSessionsFailed, globals: { theme: "light" } };
