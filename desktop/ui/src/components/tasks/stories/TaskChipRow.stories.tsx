import type { Meta, StoryObj } from "@storybook/react-vite";
import { useState } from "react";
import { expect, userEvent, waitFor, within } from "storybook/test";
import type { TaskContract } from "../../../api/types/tasks";
import { TaskChipRow } from "../TaskChipRow";
import { SeededTasks, storyRepository, storyTask } from "./taskStoryData";

interface RowProps {
  initial?: string[];
  disabled?: boolean;
  width?: number;
}

function Row({ initial = [], disabled = false, width = 520 }: RowProps) {
  const [tasks, setTasks] = useState<TaskContract[]>(() => initial.map(storyTask));
  const [open, setOpen] = useState(false);
  return (
    <div className="pt-80" style={{ width }}>
      <TaskChipRow label="Task context" repository={storyRepository} tasks={tasks} onChange={setTasks} pickerOpen={open} onPickerOpenChange={setOpen} disabled={disabled} />
    </div>
  );
}

function Demo(props: RowProps) {
  return (
    <SeededTasks>
      <Row {...props} />
    </SeededTasks>
  );
}

const meta = {
  title: "Building blocks/Components/Tasks/TaskChipRow",
  component: Demo,
  args: { initial: ["task-12", "task-13"] },
  parameters: {
    docs: {
      description: {
        component:
          "Row of picked task chips followed by the task picker. Each chip shows the task key and title and can be removed; the picker shrinks to a + button once a task is picked. Used for task context in New lane and the lane start box."
      }
    }
  }
} satisfies Meta<typeof Demo>;

export default meta;
type Story = StoryObj<typeof meta>;

export const WithTasks: Story = {
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const list = within(canvas.getByRole("list", { name: "Task context" }));
    await expect(list.getAllByTestId("task-chip")).toHaveLength(2);
    await expect(list.getAllByTestId("task-chip")[0]).toHaveTextContent("API-12");
    await expect(list.getByRole("button", { name: "Add task" })).not.toHaveTextContent("Task");
  }
};

export const WithTasksLight: Story = { ...WithTasks, globals: { theme: "light" } };

export const Empty: Story = {
  args: { initial: [] },
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.queryAllByTestId("task-chip")).toHaveLength(0);
    await expect(canvas.getByRole("button", { name: "Add task" })).toHaveTextContent("Task");
  }
};

export const RemoveAndAdd: Story = {
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(canvas.getByRole("button", { name: "Remove task API-12" }));
    await expect(canvas.getAllByTestId("task-chip")).toHaveLength(1);
    await userEvent.click(canvas.getByRole("button", { name: "Add task" }));
    const page = within(canvasElement.ownerDocument.body);
    const search = await page.findByRole("combobox", { name: "Search tasks" });
    await waitFor(() => expect(search).toHaveFocus());
    await userEvent.keyboard("retry");
    await waitFor(() => expect(page.getAllByRole("option")).toHaveLength(2));
    await userEvent.keyboard("{Enter}{Escape}");
    await waitFor(() => expect(canvas.getAllByTestId("task-chip")).toHaveLength(2));
    await expect(canvas.getAllByTestId("task-chip")[1]).toHaveTextContent("API-16");
  }
};

export const RemoveAndAddLight: Story = { ...RemoveAndAdd, globals: { theme: "light" } };

export const Disabled: Story = {
  args: { disabled: true },
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.queryByRole("button", { name: /^Remove task/ })).toBeNull();
    await expect(canvas.getByRole("button", { name: "Add task" })).toBeDisabled();
  }
};

export const Narrow: Story = {
  args: { initial: ["task-12", "task-13", "task-14", "task-15"], width: 300 },
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const row = canvas.getByRole("list", { name: "Task context" });
    await expect(row.scrollWidth).toBeLessThanOrEqual(row.clientWidth);
  }
};
