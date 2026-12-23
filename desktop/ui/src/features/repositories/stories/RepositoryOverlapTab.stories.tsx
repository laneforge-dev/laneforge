import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { RepositoriesPage } from "../RepositoriesPage";
import { api, loadedScenario, repositoryPageParameters, SeededRepositories, type RepositoryScenario } from "./repositoryStoryData";

const clearScenario: RepositoryScenario = {
  ...loadedScenario,
  hash: `#/repositories/${api.id}/overlap`,
  radar: { [api.id]: { ...loadedScenario.radar[api.id], overlaps: [] } }
};

const meta = {
  title: "App/Repository/Overlap/Tab",
  component: RepositoriesPage,
  parameters: repositoryPageParameters("Overlap tab of a repository (#/repositories/{id}/overlap) inside the full page, with its own sub-page sidebar."),
  args: { route: { name: "repositories", repositoryId: api.id, tab: "overlap" } }
} satisfies Meta<typeof RepositoriesPage>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Overlap: Story = {
  render: () => <SeededRepositories scenario={{ ...loadedScenario, hash: `#/repositories/${api.id}/overlap` }} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("tab", { name: /^Overlap/ })).toHaveAttribute("aria-selected", "true");
    await expect(canvas.getByRole("navigation", { name: "Overlap pages" })).toBeVisible();
    await expect(canvas.getByRole("heading", { name: "Overview" })).toBeVisible();
    await expect(canvas.getByRole("list", { name: "What this means" })).toHaveTextContent("Merge oauth-refresh or retry-policy first");
  }
};

export const OverlapLight: Story = { ...Overlap, globals: { theme: "light" } };

export const OverlapConflicts: Story = {
  render: () => <SeededRepositories scenario={{ ...loadedScenario, hash: `#/repositories/${api.id}/overlap?overlap=conflicts` }} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("heading", { name: "Same-line edits" })).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Same-line edits, 1 lane pair" })).toHaveAttribute("aria-current", "page");
    await expect(canvas.getByRole("listitem", { name: "oauth-refresh and retry-policy" })).toHaveTextContent("Both change lines 36–48 of src/http/client.ts.");
  }
};

export const OverlapConflictsLight: Story = { ...OverlapConflicts, globals: { theme: "light" } };

export const OverlapClear: Story = {
  render: () => <SeededRepositories scenario={clearScenario} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByText(/Your 3 lanes can be merged in any order/)).toBeVisible();
  }
};

export const OverlapClearLight: Story = { ...OverlapClear, globals: { theme: "light" } };

export const OverlapSidebarsIndependent: Story = {
  render: () => <SeededRepositories scenario={{ ...loadedScenario, hash: `#/repositories/${api.id}/overlap` }} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await canvas.findByRole("navigation", { name: "Overlap pages" });
    await expect(canvas.getByRole("navigation", { name: "Repositories" })).toBeInTheDocument();

    await userEvent.click(canvas.getByRole("button", { name: "Collapse page sidebar" }));
    await waitFor(() => expect(canvas.queryByRole("navigation", { name: "Repositories" })).not.toBeInTheDocument());
    await expect(canvas.getByRole("navigation", { name: "Overlap pages" })).toBeInTheDocument();

    await userEvent.click(canvas.getByRole("button", { name: "Collapse overlap sidebar" }));
    await waitFor(() => expect(canvas.queryByRole("navigation", { name: "Overlap pages" })).not.toBeInTheDocument());
    await userEvent.click(canvas.getByRole("button", { name: "Expand page sidebar" }));
    await expect(await canvas.findByRole("navigation", { name: "Repositories" })).toBeInTheDocument();
    await expect(canvas.getByRole("group", { name: "Overlap pages, collapsed" })).toBeInTheDocument();
    await expect(canvas.queryByRole("navigation", { name: "Overlap pages" })).not.toBeInTheDocument();

    await userEvent.click(canvas.getByRole("button", { name: "Expand overlap sidebar" }));
    await expect(await canvas.findByRole("navigation", { name: "Overlap pages" })).toBeInTheDocument();
    await expect(canvas.getByRole("navigation", { name: "Repositories" })).toBeInTheDocument();
  }
};
