import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, within } from "storybook/test";
import { TasksPage } from "../TasksPage";
import { renderScenario } from "./tasksStoryData";

const meta = {
  title: "App/Tasks/List",
  component: TasksPage,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "Tasks → List view grouped by status. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof TasksPage>;

export default meta;
type Story = StoryObj<typeof meta>;

export const List: Story = {
  render: () => renderScenario({}),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(await canvas.findByRole("radio", { name: "List" }));
    const todo = await canvas.findByRole("region", { name: "To do" });
    await expect(todo).toHaveTextContent("Rotate the token signing keys");
    await expect(within(todo).getAllByRole("button", { name: /^More actions for / })[0]).toBeVisible();
  }
};

export const ListLight: Story = { ...List, globals: { theme: "light" } };

export const ListNarrow: Story = {
  render: () => <div className="flex h-screen w-[820px]">{renderScenario({})}</div>,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(await canvas.findByRole("radio", { name: "List" }));
    const todo = await canvas.findByRole("region", { name: "To do" });
    const title = within(todo).getByText("Rotate the token signing keys");
    await expect(title.scrollWidth).toBeLessThanOrEqual(title.clientWidth);
  }
};

export const ListNarrowLight: Story = { ...ListNarrow, globals: { theme: "light" } };
