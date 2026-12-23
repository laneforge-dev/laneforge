import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { RepositoryTasksTab } from "../RepositoryTasksTab";
import { api, web, website, loaded, archivedTasks, trashedTasks, renderScenario, labelsMatchVisibleText } from "./tasksStoryData";

const meta = {
  title: "App/Repository/Tasks",
  component: RepositoryTasksTab,
  args: { repositoryId: "repo-1" },
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "Repository → Tasks tab: the tasks of one repository with its prefix, archive and trash. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof RepositoryTasksTab>;

export default meta;
type Story = StoryObj<typeof meta>;

export const RepositoryTab: Story = {
  render: () => renderScenario({ repositoryTab: "repo-1" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("Rate limit per API key")).toBeVisible();
    await waitFor(() => expect(canvas.queryByText("Review the checkout copy")).toBeNull());
  }
};

export const RepositoryTabLight: Story = { ...RepositoryTab, globals: { theme: "light" } };

export const RepositoryWithoutPrefix: Story = {
  render: () => renderScenario({ repositories: [api, web, website], tasks: loaded([]), repositoryTab: "repo-3" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const page = within(canvasElement.ownerDocument.body);
    const trigger = await canvas.findByRole("button", { name: /^Task prefix:/ });
    await expect(trigger).toHaveTextContent("No prefix");
    await expect(canvas.queryByRole("textbox", { name: "Search tasks" })).toBeNull();
    await expect(canvas.queryByRole("button", { name: /^Priority/ })).toBeNull();
    await expect(canvas.getAllByRole("button", { name: "New task" })).toHaveLength(2);
    await userEvent.click(trigger);
    const input = await page.findByRole("textbox", { name: "Task prefix" });
    await waitFor(() => expect(page.getByText("Task prefix for website")).toBeVisible());
    await expect(input).toHaveValue("WEB");
    await userEvent.clear(input);
    await userEvent.type(input, "w");
    await expect(await page.findByText("Use 2 to 6 uppercase letters or digits.")).toBeVisible();
    await expect(page.getByRole("button", { name: "Create prefix" })).toBeDisabled();
  }
};

export const NewTaskWithoutPrefix: Story = {
  render: () => renderScenario({ repositories: [api, web, website], tasks: loaded([]), repositoryTab: "repo-3" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const page = within(canvasElement.ownerDocument.body);
    const [newTask] = await canvas.findAllByRole("button", { name: "New task" });
    await userEvent.click(newTask);
    const dialog = within(await page.findByRole("dialog", { name: "New task" }));
    await expect(dialog.getByRole("button", { name: "Task prefix: No prefix" })).toBeVisible();
    await expect(dialog.getByRole("button", { name: /Create task/ })).toBeDisabled();
    await expect(dialog.getByText("Tasks in website need a prefix, like WEB-1.")).toBeVisible();
    await userEvent.click(dialog.getByRole("button", { name: "Set prefix" }));
    await expect(await page.findByRole("textbox", { name: "Task prefix" })).toHaveValue("WEB");
  }
};

export const NewTaskWithoutPrefixLight: Story = { ...NewTaskWithoutPrefix, globals: { theme: "light" } };

export const ArchiveEmbedded: Story = {
  parameters: labelsMatchVisibleText,
  render: () => renderScenario({ repositoryTab: "repo-1", archived: archivedTasks }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(await canvas.findByRole("button", { name: "Archive" }));
    await expect(await canvas.findByRole("heading", { level: 3, name: "Archive" })).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Back to tasks" })).toBeVisible();
    const list = within(canvas.getByRole("list", { name: "Archive" }));
    await expect(await list.findByRole("listitem", { name: "API-3 Drop the legacy session cookie" })).toHaveTextContent("Archived");
    const row = list.getAllByRole("listitem").find((item) => within(item).queryByRole("button", { name: "Move to trash: API-4" }));
    row?.focus();
    await waitFor(() => expect(list.getByRole("button", { name: "Move to trash: API-4" })).toBeVisible());
  }
};

export const ArchiveEmbeddedLight: Story = { ...ArchiveEmbedded, globals: { theme: "light" } };

export const TrashEmbedded: Story = {
  parameters: labelsMatchVisibleText,
  render: () => renderScenario({ repositoryTab: "repo-1", trashed: trashedTasks }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(await canvas.findByRole("button", { name: "Trash" }));
    await expect(await canvas.findByRole("heading", { level: 3, name: "Trash" })).toBeVisible();
    const list = within(canvas.getByRole("list", { name: "Trash" }));
    await expect(await list.findByRole("listitem", { name: "API-8 Spike gRPC health probes" })).toHaveTextContent("2 days left");
    await expect(canvas.getByRole("button", { name: "Empty trash" })).toBeVisible();
  }
};

export const TrashEmbeddedLight: Story = { ...TrashEmbedded, globals: { theme: "light" } };
