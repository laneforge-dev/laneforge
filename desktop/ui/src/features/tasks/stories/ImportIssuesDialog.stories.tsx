import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { TasksPage } from "../TasksPage";
import { renderScenario } from "./tasksStoryData";

const meta = {
  title: "App/Tasks/Import issues",
  component: TasksPage,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "Import from GitHub: pick open issues of a repository with a GitHub remote and import them as tasks. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof TasksPage>;

export default meta;
type Story = StoryObj<typeof meta>;

export const ImportIssues: Story = {
  render: () => renderScenario({ repositoryTab: "repo-1" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(await canvas.findByRole("button", { name: "Import from GitHub" }));
    const dialog = within(await within(canvasElement.ownerDocument.body).findByRole("dialog", { name: "Import from GitHub" }));
    const issue = await dialog.findByRole("checkbox", { name: "Import issue #118" });
    await userEvent.click(issue);
    await expect(dialog.getByRole("button", { name: "Import 1 issue" })).toBeEnabled();
    await expect(dialog.getByText("Imported")).toBeVisible();
    await expect(within(dialog.getByRole("list", { name: "Open issues" })).getAllByRole("listitem")).toHaveLength(2);
  }
};

export const ImportIssuesLight: Story = { ...ImportIssues, globals: { theme: "light" } };

export const ImportIssuesListsRepositoriesWithRemote: Story = {
  render: () => renderScenario({}),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const page = within(canvasElement.ownerDocument.body);
    await userEvent.click((await canvas.findAllByRole("button", { name: "Import from GitHub" }))[0]);
    const dialog = within(await page.findByRole("dialog", { name: "Import from GitHub" }));
    await waitFor(() => expect(dialog.getByRole("combobox", { name: "Repository" })).toHaveTextContent("api-gateway"));
    await userEvent.click(dialog.getByRole("combobox", { name: "Repository" }));
    await expect(await page.findAllByRole("option")).toHaveLength(1);
  }
};

export const ImportIssuesWhenRemoteCheckFails: Story = {
  render: () => renderScenario({ issueRepositoriesFail: true }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const page = within(canvasElement.ownerDocument.body);
    await userEvent.click((await canvas.findAllByRole("button", { name: "Import from GitHub" }))[0]);
    const dialog = within(await page.findByRole("dialog", { name: "Import from GitHub" }));
    const trigger = dialog.getByRole("combobox", { name: "Repository" });
    await waitFor(() => expect(trigger).toBeEnabled());
    await userEvent.click(trigger);
    await expect(await page.findAllByRole("option")).toHaveLength(2);
  }
};
