import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent } from "storybook/test";
import { TasksPage } from "../TasksPage";
import { renderScenario, pickerLabels, openDetailLabels } from "./tasksStoryData";

const meta = {
  title: "App/Tasks/Label picker",
  component: TasksPage,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "The label picker opened from a task's properties: pick, search, create and edit labels. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof TasksPage>;

export default meta;
type Story = StoryObj<typeof meta>;

export const DetailLabelPicker: Story = {
  render: () => renderScenario({ taskId: "task-12", labels: pickerLabels }),
  play: async ({ canvasElement }) => {
    const picker = await openDetailLabels(canvasElement);
    await expect(await picker.findByRole("checkbox", { name: "auth" })).toHaveAttribute("aria-checked", "true");
    await expect(picker.getByText("1 selected")).toBeVisible();
    await userEvent.type(picker.getByRole("textbox", { name: "Search or create a label" }), "infra");
    await expect(picker.getByText("Create “infra” with Enter")).toBeVisible();
  }
};

export const DetailLabelPickerLight: Story = {
  globals: { theme: "light" },
  render: () => renderScenario({ taskId: "task-12", labels: pickerLabels }),
  play: async ({ canvasElement }) => {
    const picker = await openDetailLabels(canvasElement);
    await expect(await picker.findByRole("checkbox", { name: "auth" })).toBeVisible();
  }
};

export const DetailLabelPickerEmpty: Story = {
  render: () => renderScenario({ taskId: "task-16", labels: [] }),
  play: async ({ canvasElement }) => {
    const picker = await openDetailLabels(canvasElement);
    await expect(await picker.findByText("Type a name to create your first label")).toBeVisible();
    await expect(picker.queryByRole("button", { name: "Clear labels" })).toBeNull();
    await expect(picker.getByRole("button", { name: "Create label" })).toBeDisabled();
  }
};

export const DetailLabelEdit: Story = {
  render: () => renderScenario({ taskId: "task-12", labels: pickerLabels }),
  play: async ({ canvasElement }) => {
    const picker = await openDetailLabels(canvasElement);
    await userEvent.click(await picker.findByRole("button", { name: "Edit auth" }));
    await expect(picker.getByRole("textbox", { name: "Label name" })).toHaveValue("auth");
    await expect(picker.getByRole("radio", { name: "Purple" })).toHaveAttribute("aria-checked", "true");
    await expect(picker.getByText(/Used by \d+ tasks?\./)).toBeVisible();
  }
};

export const DetailLabelEditLight: Story = {
  globals: { theme: "light" },
  render: () => renderScenario({ taskId: "task-12", labels: pickerLabels }),
  play: async ({ canvasElement }) => {
    const picker = await openDetailLabels(canvasElement);
    await userEvent.click(await picker.findByRole("button", { name: "Edit auth" }));
    await expect(picker.getByRole("textbox", { name: "Label name" })).toBeVisible();
  }
};
