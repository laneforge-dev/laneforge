import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { ariaKeyShortcuts, keyParts } from "@/lib/keys";
import { useAttachments } from "../../attachments/useAttachments";
import { lane } from "../../../test/fixtures";
import { LaneStartBox } from "../LaneStartBox";
import { SeededTasks } from "../../tasks/stories/taskStoryData";

const radarLane = lane({ id: "lane-oauth", repositoryId: "repo-1", name: "OAuth refresh", branch: "lf/oauth-refresh" });

function Box({ laneId }: { laneId: string }) {
  const attachments = useAttachments(`story-${laneId}`);
  return <LaneStartBox lane={{ id: laneId, repositoryId: "repo-1", radarLane: { ...radarLane, id: laneId } }} attachments={attachments} className="w-[640px]" />;
}

function Demo({ laneId = "lane-oauth" }: { laneId?: string }) {
  return (
    <SeededTasks>
      <div className="pt-80">
        <Box laneId={laneId} />
      </div>
    </SeededTasks>
  );
}

const meta = {
  title: "Building blocks/Components/Lanes/LaneStartBox",
  component: Demo,
  parameters: {
    docs: {
      description: {
        component:
          "Composer shown in a lane without an agent run, on the lane page and in the Home side panel. Tasks already linked to the lane start as task context. Pick the agent, model and permission mode, then start with ⌘↵. The submit button stays disabled until there is a prompt, a task or an attachment. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof Demo>;

export default meta;
type Story = StoryObj<typeof meta>;

export const LinkedTask: Story = {
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const context = within(canvas.getByRole("list", { name: "Task context" }));
    await waitFor(() => expect(context.getAllByTestId("task-chip")).toHaveLength(1));
    await expect(context.getByTestId("task-chip")).toHaveTextContent("API-12");
    await expect(canvas.getByRole("textbox", { name: "Start an agent in this lane" })).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Start agent" })).toBeEnabled();
    await expect(canvas.getByRole("button", { name: "Start agent" })).toHaveAttribute("aria-keyshortcuts", ariaKeyShortcuts(keyParts({ key: "↵", mod: true })));
  }
};

export const LinkedTaskLight: Story = { ...LinkedTask, globals: { theme: "light" } };

export const Empty: Story = {
  args: { laneId: "lane-empty" },
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.queryAllByTestId("task-chip")).toHaveLength(0);
    await expect(canvas.getByRole("button", { name: "Start agent" })).toBeDisabled();
    await userEvent.type(canvas.getByRole("textbox", { name: "Start an agent in this lane" }), "Normalize the token expiry to UTC");
    await expect(canvas.getByRole("button", { name: "Start agent" })).toBeEnabled();
  }
};

export const EmptyLight: Story = { ...Empty, globals: { theme: "light" } };

export const RemoveTask: Story = {
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(await canvas.findByRole("button", { name: "Remove task API-12" }));
    await expect(canvas.queryAllByTestId("task-chip")).toHaveLength(0);
    await expect(canvas.getByRole("textbox", { name: "Start an agent in this lane" })).toHaveFocus();
    await expect(canvas.getByRole("button", { name: "Start agent" })).toBeDisabled();
  }
};
