import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, within } from "storybook/test";
import { RepositoriesPage } from "../RepositoriesPage";
import { api, loadedScenario, repositoryPageParameters, SeededRepositories, usageScenario } from "./repositoryStoryData";

const meta = {
  title: "App/Repository/Usage",
  component: RepositoriesPage,
  parameters: repositoryPageParameters("Usage tab of a repository (#/repositories/{id}/usage): tokens and cost per lane in the selected window."),
  args: { route: { name: "repositories", repositoryId: api.id, tab: "usage" } }
} satisfies Meta<typeof RepositoriesPage>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Usage: Story = {
  render: () => <SeededRepositories scenario={usageScenario} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("tab", { name: "Usage" })).toHaveAttribute("aria-selected", "true");
    const table = await canvas.findByRole("table", { name: "Usage by lane" });
    await expect(within(table).getAllByTestId("repository-usage-row")).toHaveLength(3);
    await expect(within(table).getByRole("button", { name: "oauth-refresh" })).toBeVisible();
    await expect(canvas.getByTestId("repository-usage-total")).toHaveTextContent("52.3K tokens · $0.41");
  }
};

export const UsageLight: Story = { ...Usage, globals: { theme: "light" } };

export const UsageEmpty: Story = {
  render: () => <SeededRepositories scenario={{ ...loadedScenario, hash: `#/repositories/${api.id}/usage` }} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByText("No usage in this window yet")).toBeVisible();
  }
};

export const UsageEmptyLight: Story = { ...UsageEmpty, globals: { theme: "light" } };
