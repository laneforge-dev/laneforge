import type { Meta, StoryObj } from "@storybook/react-vite";
import { useState } from "react";
import { expect, userEvent, waitFor, within } from "storybook/test";
import type { TaskContract } from "../../../api/types/tasks";
import { newTaskStore } from "../../../domain/tasks/newTask";
import { TaskPicker } from "../TaskPicker";
import { SeededTasks, storyRepository, storyTask, type TaskStoryScenario } from "./taskStoryData";

interface PickerProps {
  initial?: TaskContract[];
  startOpen?: boolean;
  repositoryMissing?: boolean;
  scenario?: TaskStoryScenario;
}

function Picker({ initial = [], startOpen = false, repositoryMissing = false }: Omit<PickerProps, "scenario">) {
  const [value, setValue] = useState<TaskContract[]>(initial);
  const [open, setOpen] = useState(startOpen);
  return (
    <div className="grid w-[420px] gap-2 pt-80 text-[13px]">
      <TaskPicker repository={repositoryMissing ? undefined : storyRepository} value={value} onChange={setValue} open={open} onOpenChange={setOpen} compact={value.length > 0} />
      <p className="m-0 text-muted-foreground" data-testid="picked">
        {value.length === 0 ? "No tasks picked" : value.map((task) => task.key).join(", ")}
      </p>
    </div>
  );
}

function Demo({ scenario, ...props }: PickerProps) {
  return (
    <SeededTasks scenario={scenario}>
      <Picker {...props} />
    </SeededTasks>
  );
}

async function openPicker(canvasElement: HTMLElement) {
  const canvas = within(canvasElement);
  await userEvent.click(canvas.getByRole("button", { name: "Add task" }));
  const page = within(canvasElement.ownerDocument.body);
  const search = await page.findByRole("combobox", { name: "Search tasks" });
  await waitFor(() => expect(search).toHaveFocus());
  return { page, search };
}

const meta = {
  title: "Building blocks/Components/Tasks/TaskPicker",
  component: Demo,
  parameters: {
    docs: {
      description: {
        component:
          "Multi-select popover for linking tasks to a lane, used by the New lane dialog and the lane start box. It lists the repository's open tasks with picked ones first, filters as you type, moves with ↑ ↓ and toggles with Enter. The last row opens New task with the typed title. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof Demo>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Closed: Story = {
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.getByRole("button", { name: "Add task" })).toHaveTextContent("Task");
  }
};

export const Open: Story = {
  play: async ({ canvasElement }) => {
    const { page } = await openPicker(canvasElement);
    const list = within(page.getByRole("listbox", { name: "Tasks" }));
    await expect(list.getByRole("option", { name: /API-13 Rotate the token signing keys/ })).toBeVisible();
    await expect(list.queryByRole("option", { name: /WEB-6/ })).toBeNull();
    await expect(list.queryByRole("option", { name: /API-40/ })).toBeNull();
    await expect(list.getByRole("option", { name: "New task" })).toBeVisible();
  }
};

export const OpenLight: Story = { ...Open, globals: { theme: "light" } };

export const PickWithKeyboard: Story = {
  play: async ({ canvasElement }) => {
    const { page } = await openPicker(canvasElement);
    await userEvent.keyboard("rotate");
    const list = within(page.getByRole("listbox", { name: "Tasks" }));
    await waitFor(() => expect(list.getAllByRole("option")).toHaveLength(2));
    await userEvent.keyboard("{Enter}");
    await expect(list.getByRole("option", { name: /API-13/ })).toHaveAttribute("aria-selected", "true");
    await userEvent.keyboard("{Escape}");
    await expect(within(canvasElement).getByTestId("picked")).toHaveTextContent("API-13");
  }
};

export const PickWithKeyboardLight: Story = { ...PickWithKeyboard, globals: { theme: "light" } };

export const PickedFirst: Story = {
  args: { initial: [storyTask("task-16")] },
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.getByTestId("picked")).toHaveTextContent("API-16");
    await userEvent.click(canvas.getByRole("button", { name: "Add task" }));
    const page = within(canvasElement.ownerDocument.body);
    const options = within(await page.findByRole("listbox", { name: "Tasks" })).getAllByRole("option");
    await expect(options[0]).toHaveAccessibleName(/API-16/);
    await expect(options[0]).toHaveAttribute("aria-selected", "true");
  }
};

export const NoMatch: Story = {
  play: async ({ canvasElement }) => {
    const { page } = await openPicker(canvasElement);
    await userEvent.keyboard("kubernetes");
    await expect(await page.findByText("No tasks match your search.")).toBeVisible();
  }
};

export const NoOpenTasks: Story = {
  args: { scenario: { tasks: [] } },
  play: async ({ canvasElement }) => {
    const { page } = await openPicker(canvasElement);
    await expect(await page.findByText("No open tasks in this repository.")).toBeVisible();
  }
};

export const CreateFromSearch: Story = {
  play: async ({ canvasElement }) => {
    const { page } = await openPicker(canvasElement);
    await userEvent.keyboard("Log the provider latency");
    await userEvent.click(page.getByRole("option", { name: "New task" }));
    await waitFor(() => expect(newTaskStore.get()).toMatchObject({ repositoryId: "repo-1", title: "Log the provider latency", status: "todo" }));
  }
};

export const WithoutRepository: Story = {
  args: { repositoryMissing: true },
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.getByRole("button", { name: "Add task" })).toBeDisabled();
  }
};

export const WithoutRepositoryLight: Story = { ...WithoutRepository, globals: { theme: "light" } };
