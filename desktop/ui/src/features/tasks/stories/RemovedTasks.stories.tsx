import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, within } from "storybook/test";
import { TasksPage } from "../TasksPage";
import { archivedTasks, trashedTasks, renderScenario, labelsMatchVisibleText } from "./tasksStoryData";

const meta = {
  title: "App/Tasks/Archive and trash",
  component: TasksPage,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "Archive and Trash pages of the Tasks page. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof TasksPage>;

export default meta;
type Story = StoryObj<typeof meta>;

export const ArchiveStandalone: Story = {
  parameters: labelsMatchVisibleText,
  render: () => renderScenario({ removed: "archive", archived: archivedTasks }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("heading", { level: 2, name: "Archive" })).toBeVisible();
    await expect(canvas.getByText("Done and canceled tasks move here after 14 days")).toBeVisible();
    await expect(await canvas.findByRole("listitem", { name: "API-4 Move health checks to /livez" })).toHaveTextContent("api-gateway");
  }
};

export const ArchiveStandaloneLight: Story = { ...ArchiveStandalone, globals: { theme: "light" } };

export const TrashStandalone: Story = {
  parameters: labelsMatchVisibleText,
  render: () => renderScenario({ removed: "trash", trashed: trashedTasks }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("heading", { level: 2, name: "Trash" })).toBeVisible();
    await expect(await canvas.findByRole("listitem", { name: "API-7 Prototype a GraphQL gateway" })).toHaveTextContent("11 days left");
    await userEvent.click(canvas.getByRole("button", { name: "Empty trash" }));
    const confirm = await within(canvasElement.ownerDocument.body).findByRole("alertdialog", { name: "Empty the trash?" });
    await expect(confirm).toHaveTextContent("All 2 tasks in the trash are deleted for good.");
  }
};

export const TrashStandaloneLight: Story = { ...TrashStandalone, globals: { theme: "light" } };

export const TrashEmpty: Story = {
  render: () => renderScenario({ removed: "trash" }),
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByText("Trash is empty")).toBeVisible();
  }
};

export const TrashEmptyLight: Story = { ...TrashEmpty, globals: { theme: "light" } };
