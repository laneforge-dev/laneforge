import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { RepositoriesPage } from "../RepositoriesPage";
import { api, loadedScenario, repositoryPageParameters, SeededRepositories, type RepositoryScenario } from "./repositoryStoryData";

const emptyScenario: RepositoryScenario = {
  ...loadedScenario,
  radar: { [api.id]: { ...loadedScenario.radar[api.id], lanes: loadedScenario.radar[api.id].lanes.slice(0, 1), overlaps: [] } },
  agents: []
};

const loadingScenario: RepositoryScenario = { ...loadedScenario, radar: {} };

const missingScenario: RepositoryScenario = { ...loadedScenario, hash: "#/repositories/repo-gone" };

const meta = {
  title: "App/Repository/Page",
  component: RepositoriesPage,
  parameters: repositoryPageParameters("The selected repository: header, actions menu and tab routing, plus the empty, loading and not-found states."),
  args: { route: { name: "repositories", repositoryId: api.id } }
} satisfies Meta<typeof RepositoriesPage>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Tasks: Story = {
  render: () => <SeededRepositories scenario={{ ...loadedScenario, hash: `#/repositories/${api.id}/tasks` }} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByRole("tab", { name: "Tasks" })).toHaveAttribute("aria-selected", "true");
  }
};

export const TasksLight: Story = { ...Tasks, globals: { theme: "light" } };

export const Empty: Story = {
  render: () => <SeededRepositories scenario={emptyScenario} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByRole("heading", { name: "No lanes yet" })).toBeVisible();
    await expect(within(canvasElement).queryByRole("heading", { name: /^Lanes/ })).toBeNull();
  }
};

export const EmptyLight: Story = { ...Empty, globals: { theme: "light" } };

export const Loading: Story = {
  render: () => <SeededRepositories scenario={loadingScenario} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByText("Checking lanes…")).toBeVisible();
  }
};

export const LoadingLight: Story = { ...Loading, globals: { theme: "light" } };

export const NotFound: Story = {
  render: () => <SeededRepositories scenario={missingScenario} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByText("Repository not found")).toBeVisible();
  }
};

export const NotFoundLight: Story = { ...NotFound, globals: { theme: "light" } };

export const ActionsMenu: Story = {
  render: () => <SeededRepositories scenario={loadedScenario} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(await canvas.findByRole("button", { name: "More actions for api-gateway" }));
    const menu = within(await within(canvasElement.ownerDocument.body).findByRole("menu"));
    await waitFor(() => expect(menu.getByRole("menuitem", { name: "New lane…" })).toBeVisible());
    await expect(menu.getByRole("menuitem", { name: "Import sessions…" })).toBeVisible();
    await expect(menu.getByRole("menuitem", { name: "Archive all lanes…" })).toBeVisible();
    await expect(menu.getByRole("menuitem", { name: "Delete all lanes…" })).toBeVisible();
    await expect(menu.getByRole("menuitem", { name: "Remove repository…" })).toBeVisible();
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(within(canvasElement.ownerDocument.body).queryByRole("menu")).toBeNull());
  }
};

export const ActionsMenuLight: Story = { ...ActionsMenu, globals: { theme: "light" } };
