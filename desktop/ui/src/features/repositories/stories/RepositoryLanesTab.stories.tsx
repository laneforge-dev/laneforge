import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, within } from "storybook/test";
import { RepositoriesPage } from "../RepositoriesPage";
import { api, loadedScenario, repositoryPageParameters, SeededRepositories } from "./repositoryStoryData";

const meta = {
  title: "App/Repository/Lanes",
  component: RepositoriesPage,
  parameters: repositoryPageParameters("Lanes tab of a repository (#/repositories/{id}): the lane list with its filter row and New lane."),
  args: { route: { name: "repositories", repositoryId: api.id } }
} satisfies Meta<typeof RepositoriesPage>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Lanes: Story = {
  render: () => <SeededRepositories scenario={loadedScenario} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("heading", { name: "api-gateway" })).toBeVisible();
    await expect(canvas.getByRole("tab", { name: /^Lanes/ })).toHaveAttribute("aria-selected", "true");
    await expect(canvas.queryByRole("button", { name: "More options…" })).toBeNull();
    const filterRowNewLane = canvas.getAllByRole("button", { name: "New lane…" }).find((button) => !button.closest("header") && button.hasAttribute("data-header-primary"));
    await expect(filterRowNewLane).toBeDefined();
    await userEvent.hover(filterRowNewLane!);
    await expect(await within(canvasElement.ownerDocument.body).findByRole("tooltip")).toHaveTextContent(/New lane/);
  }
};

export const LanesLight: Story = { ...Lanes, globals: { theme: "light" } };
