import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { RepositoriesPage } from "../RepositoriesPage";
import { api, loadedScenario, repositoryPageParameters, SeededRepositories } from "./repositoryStoryData";

const settingsScenario = { ...loadedScenario, hash: `#/repositories/${api.id}/settings` };

const meta = {
  title: "App/Repository/Settings",
  component: RepositoriesPage,
  parameters: repositoryPageParameters("Settings tab of a repository (#/repositories/{id}/settings): task prefixes and removing the repository."),
  args: { route: { name: "repositories", repositoryId: api.id, tab: "settings" } }
} satisfies Meta<typeof RepositoriesPage>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Settings: Story = {
  render: () => <SeededRepositories scenario={settingsScenario} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("12 tasks")).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Make default: UI" })).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Remove prefix OPS" })).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Remove" })).toBeVisible();
  }
};

export const SettingsLight: Story = { ...Settings, globals: { theme: "light" } };

function rightEdge(element: HTMLElement) {
  return Math.round(element.getBoundingClientRect().right);
}

export const SettingsAddingPrefix: Story = {
  render: () => <SeededRepositories scenario={settingsScenario} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const prefixes = within(await canvas.findByRole("region", { name: "Task prefixes" }));
    await prefixes.findByText("12 tasks");
    const add = prefixes.getByRole("button", { name: "Add prefix" });
    const removeOps = prefixes.getByRole("button", { name: "Remove prefix OPS" });
    await expect(rightEdge(add)).toBe(rightEdge(removeOps));
    await expect(add.getBoundingClientRect().width).toBe(removeOps.getBoundingClientRect().width);
    await userEvent.click(add);
    const input = prefixes.getByRole("textbox", { name: "New task prefix" });
    await waitFor(() => expect(input).toHaveFocus());
    await userEvent.type(input, "core");
    const submit = prefixes.getByRole("button", { name: "Add prefix" });
    const cancel = prefixes.getByRole("button", { name: "Cancel" });
    await expect(rightEdge(submit)).toBe(rightEdge(removeOps));
    await expect(cancel.getBoundingClientRect().right).toBeLessThan(submit.getBoundingClientRect().left);
  }
};

export const SettingsAddingPrefixLight: Story = { ...SettingsAddingPrefix, globals: { theme: "light" } };
