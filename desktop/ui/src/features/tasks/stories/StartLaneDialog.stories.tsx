import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, within } from "storybook/test";
import { ariaKeyShortcuts, keyParts } from "@/lib/keys";
import { TasksPage } from "../TasksPage";
import { renderScenario } from "./tasksStoryData";

const meta = {
  title: "App/Tasks/Start lane",
  component: TasksPage,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "Start lane from a task: the New lane dialog with the task chip and a branch name derived from the task. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof TasksPage>;

export default meta;
type Story = StoryObj<typeof meta>;

export const StartLane: Story = {
  render: () => renderScenario({ taskId: "task-12" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(await canvas.findByRole("button", { name: "Start lane…" }));
    const dialog = within(await within(canvasElement.ownerDocument.body).findByRole("dialog", { name: "New lane" }));
    await expect(dialog.getByRole("textbox", { name: "Branch name" })).toHaveValue("api-12-fix-oauth-token-refresh-after-provider-timeouts");
    await expect(dialog.getAllByRole("textbox")).toHaveLength(1);
    await expect(dialog.getByTestId("task-chip")).toHaveTextContent("API-12");
    await expect(dialog.getByRole("button", { name: /^Base branch:/ })).toBeVisible();
    await expect(dialog.getByRole("button", { name: "Create lane" })).toBeEnabled();
    await expect(dialog.getByRole("button", { name: "Create lane" })).toHaveAttribute("aria-keyshortcuts", ariaKeyShortcuts(keyParts({ key: "↵", mod: true })));
  }
};

export const StartLaneLight: Story = { ...StartLane, globals: { theme: "light" } };
