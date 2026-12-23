import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { boardTasks } from "../../../domain/tasks/taskFixtures";
import { TasksPage } from "../TasksPage";
import { renderScenario, startEditing } from "./tasksStoryData";

const meta = {
  title: "App/Tasks/Detail",
  component: TasksPage,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "Task detail: description editor, checklist, properties and linked lanes. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof TasksPage>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Detail: Story = {
  render: () => renderScenario({ taskId: "task-12" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("heading", { name: "Fix OAuth token refresh after provider timeouts" })).toBeVisible();
    await expect(canvas.getByRole("checkbox", { name: "Checklist item 1" })).toBeChecked();
    await expect(canvas.getByRole("complementary", { name: "Properties" })).toHaveTextContent("Urgent");
  }
};

export const DetailLight: Story = {
  globals: { theme: "light" },
  render: () => renderScenario({ taskId: "task-12" })
};

export const DetailEditing: Story = {
  render: () => renderScenario({ taskId: "task-12" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(await canvas.findByRole("button", { name: "Edit description" }));
    await expect((canvas.getByRole("textbox", { name: "Description" }) as HTMLTextAreaElement).value).toContain("- [x] Normalize token expiry to UTC");
    await expect(canvas.getByRole("button", { name: "Checklist" })).toBeVisible();
  }
};

export const DetailEditingLight: Story = { ...DetailEditing, globals: { theme: "light" } };

export const DetailEditorMaximized: Story = {
  render: () => renderScenario({ taskId: "task-12" }),
  play: async ({ canvasElement }) => {
    await startEditing(canvasElement);
    await userEvent.click(within(canvasElement).getByRole("button", { name: "Full screen" }));
    const page = within(canvasElement.ownerDocument.body);
    const editor = within(await page.findByRole("dialog", { name: "Description" }));
    await userEvent.click(editor.getByRole("radio", { name: "Split" }));
    await expect(editor.getByRole("radio", { name: "Split" })).toBeChecked();
    await expect(editor.getByRole("button", { name: "Exit full screen" })).toBeVisible();
    await expect(editor.getByText("Normalize token expiry to UTC")).toBeVisible();
  }
};

export const DetailEditorMaximizedLight: Story = { ...DetailEditorMaximized, globals: { theme: "light" } };

export const DetailDiscardChanges: Story = {
  render: () => renderScenario({ taskId: "task-12" }),
  play: async ({ canvasElement }) => {
    const input = await startEditing(canvasElement);
    await userEvent.type(input, "{Enter}Log the provider latency");
    await userEvent.keyboard("{Escape}");
    const confirm = within(await within(canvasElement.ownerDocument.body).findByRole("alertdialog", { name: "Discard changes?" }));
    await expect(confirm.getByText("Your edits to the description will be lost.")).toBeVisible();
    await expect(confirm.getByRole("button", { name: "Keep editing" })).toBeVisible();
    await expect(confirm.getByRole("button", { name: "Discard" })).toBeVisible();
  }
};

export const DetailDiscardChangesLight: Story = { ...DetailDiscardChanges, globals: { theme: "light" } };

export const DetailMissing: Story = {
  render: () => renderScenario({ taskId: "task-404" }),
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByText("Task not found")).toBeVisible();
  }
};

export const DetailInTrash: Story = {
  render: () =>
    renderScenario({
      taskId: "task-9",
      getTask: async () => ({ ...boardTasks()[0], id: "task-9", key: "API-9", title: "Cache provider metadata", deletedAt: "2026-12-17T09:00:00Z" })
    }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("This task is in the trash.")).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Restore" })).toBeVisible();
  }
};

export const DetailLinkLane: Story = {
  parameters: { a11y: { config: { rules: [{ id: "aria-dialog-name", enabled: false }] } } },
  render: () => renderScenario({ taskId: "task-12" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(await canvas.findByRole("button", { name: "Link lane…" }));
    const search = await within(canvasElement.ownerDocument.body).findByRole("textbox", { name: "Link a lane" });
    await expect(search).toHaveFocus();
    const picker = within(search.closest<HTMLElement>("[data-slot=popover-content]") ?? canvasElement.ownerDocument.body);
    await waitFor(() => expect(picker.getByRole("button", { name: /Retry headers/ })).toBeVisible());
    await expect(picker.getByRole("button", { name: /Metrics export/ })).toBeVisible();
    await expect(picker.queryByRole("button", { name: /OAuth refresh/ })).toBeNull();
    await expect(picker.getByRole("button", { name: "Start a new lane for API-12…" })).toBeVisible();
  }
};

export const DetailLinkLaneLight: Story = { ...DetailLinkLane, globals: { theme: "light" } };
