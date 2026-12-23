import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { TasksPage } from "../TasksPage";
import { api, web, website, renderScenario } from "./tasksStoryData";

const meta = {
  title: "App/Tasks/New task",
  component: TasksPage,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "The New task dialog opened from the Tasks page: repository, prefix, title, description, status and priority. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof TasksPage>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {
  render: () => renderScenario({}),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const page = within(canvasElement.ownerDocument.body);
    const [newTask] = await canvas.findAllByRole("button", { name: "New task" });
    await userEvent.click(newTask);
    const dialog = within(await page.findByRole("dialog", { name: "New task" }));
    const title = dialog.getByRole("textbox", { name: "Title" });
    await waitFor(() => expect(title).toHaveFocus());
    const repository = dialog.getByRole("combobox", { name: "Repository" });
    await expect(repository).toHaveTextContent("Choose a repository…");
    await expect(dialog.getByRole("button", { name: /Create task/ })).toBeDisabled();
    await userEvent.click(repository);
    await userEvent.click(await page.findByRole("option", { name: "api-gateway" }));
    await waitFor(() => expect(repository).toHaveTextContent("api-gateway"));
    await expect(dialog.queryByRole("combobox", { name: "Task prefix" })).toBeNull();
    await expect(dialog.getByRole("button", { name: /Create task/ })).toBeEnabled();
    await userEvent.click(dialog.getByRole("button", { name: /Create task/ }));
    const titleError = await dialog.findByText("Enter a title.");
    await expect(titleError).toBeVisible();
    await expect(title).toHaveAttribute("aria-invalid", "true");
    await expect(title).toHaveAccessibleDescription("Enter a title.");
    await expect(titleError.getBoundingClientRect().top).toBeLessThan(dialog.getByRole("textbox", { name: "Description" }).getBoundingClientRect().top);
    await userEvent.type(title, "Cache provider metadata");
    await expect(dialog.queryByText("Enter a title.")).toBeNull();
    await expect(dialog.getByRole("button", { name: /Create task/ })).toBeEnabled();
  }
};

export const DefaultLight: Story = { ...Default, globals: { theme: "light" } };

export const NewTaskPrefixSelect: Story = {
  render: () => renderScenario({ repositories: [{ ...api, taskPrefixes: ["API", "UI"] }, web, website], repositoryTab: "repo-1" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const page = within(canvasElement.ownerDocument.body);
    await userEvent.click(await canvas.findByRole("button", { name: "New task" }));
    const dialog = within(await page.findByRole("dialog", { name: "New task" }));
    const select = dialog.getByRole("combobox", { name: "Task prefix" });
    await expect(select).toHaveTextContent("API");
    await userEvent.click(select);
    await expect(await page.findByRole("option", { name: "UI" })).toBeVisible();
  }
};
