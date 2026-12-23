import type { Meta, StoryObj } from "@storybook/react-vite";
import { useState } from "react";
import { GitBranch, ListTodo, Tag } from "lucide-react";
import { expect, fn, userEvent, within } from "storybook/test";
import { AddChip, Chip } from "../Chip";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";

const meta = {
  title: "Building blocks/Components/Chip",
  component: Chip,
  args: { children: "Fix OAuth token refresh", code: "API-12" },
  parameters: {
    docs: {
      description: {
        component:
          "`Chip` shows a picked value such as a task, label or branch, with an optional code, icon and remove button. `AddChip` is the ghost button next to chips that opens a picker; without children it collapses to a square icon button."
      }
    }
  }
} satisfies Meta<typeof Chip>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const Variants: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="plain">
        <Chip>backend</Chip>
      </Specimen>
      <Specimen label="with code">
        <Chip code="API-12">Fix OAuth token refresh</Chip>
      </Specimen>
      <Specimen label="with icon">
        <Chip icon={<GitBranch aria-hidden="true" className="size-3.5 text-muted-foreground" />}>lf/oauth-refresh</Chip>
      </Specimen>
      <Specimen label="removable">
        <Chip code="API-13" onRemove={() => undefined} removeLabel="Remove task API-13">
          Rotate the token signing keys
        </Chip>
      </Specimen>
      <Specimen label="truncated">
        <div className="w-[200px]">
          <Chip code="API-14">Surface refresh errors in the client SDK and log the provider latency</Chip>
        </div>
      </Specimen>
      <Specimen label="add chip">
        <AddChip icon={<ListTodo aria-hidden="true" />}>Task</AddChip>
        <AddChip aria-label="Add label" icon={<Tag aria-hidden="true" />} />
        <AddChip disabled>Task</AddChip>
      </Specimen>
    </Matrix>
  )
};

function Picked({ onAdd }: { onAdd: () => void }) {
  const [tasks, setTasks] = useState([
    { key: "API-12", title: "Fix OAuth token refresh" },
    { key: "API-13", title: "Rotate the token signing keys" }
  ]);
  return (
    <ul aria-label="Task context" className="m-0 flex list-none flex-wrap items-center gap-1.5 p-0">
      {tasks.map((task) => (
        <li key={task.key} className="flex">
          <Chip code={task.key} className="h-7" onRemove={() => setTasks((current) => current.filter((item) => item.key !== task.key))} removeLabel={`Remove task ${task.key}`}>
            {task.title}
          </Chip>
        </li>
      ))}
      <li className="flex">
        <AddChip aria-label="Add task" onClick={onAdd} />
      </li>
    </ul>
  );
}

const addTask = fn();

export const RemoveAndAdd: Story = {
  render: () => <Picked onAdd={addTask} />,
  play: async ({ canvasElement }) => {
    addTask.mockClear();
    const canvas = within(canvasElement);
    await userEvent.click(canvas.getByRole("button", { name: "Remove task API-12" }));
    await expect(canvas.queryByText("Fix OAuth token refresh")).toBeNull();
    await expect(canvas.getAllByRole("listitem")).toHaveLength(2);
    await userEvent.click(canvas.getByRole("button", { name: "Add task" }));
    await expect(addTask).toHaveBeenCalledOnce();
  }
};

export const RemoveAndAddLight: Story = { ...RemoveAndAdd, globals: { theme: "light" } };

export const Themes: Story = {
  render: () => (
    <ThemePair>
      <div className="flex flex-wrap gap-1.5">
        <Chip code="API-12">Fix OAuth token refresh</Chip>
        <Chip onRemove={() => undefined} removeLabel="Remove label backend">
          backend
        </Chip>
        <AddChip>Task</AddChip>
      </div>
    </ThemePair>
  )
};
