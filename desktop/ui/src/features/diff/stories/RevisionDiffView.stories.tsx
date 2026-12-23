import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect, useState } from "react";
import { expect, within } from "storybook/test";
import type { RevisionKind } from "../../../api/types/radar";
import { RevisionDiffView } from "../RevisionDiffView";
import { commitSha, history, resetDiff, seedDiff, stashSha, type DiffScenario } from "./diffStoryData";

function Seeded({ scenario, kind = "commit", sha = commitSha }: { scenario: DiffScenario; kind?: RevisionKind; sha?: string }) {
  useState(() => seedDiff(scenario));
  useEffect(() => resetDiff, []);
  return (
    <div className="h-[760px]">
      <RevisionDiffView repositoryId="repo-1" laneId="lane-1" kind={kind} sha={sha} path={null} />
    </div>
  );
}

const meta = {
  title: "App/Lane/Revision",
  component: RevisionDiffView,
  args: { repositoryId: "repo-1", laneId: "lane-1", kind: "commit", sha: commitSha, path: null },
  parameters: {
    layout: "fullscreen",
    a11y: { context: { exclude: [".monaco-editor"] } },
    docs: {
      description: {
        component: "Diff of one commit or stash in a lane. The radar store and the host client are mocked. Use the theme toolbar to check light and dark."
      }
    }
  }
} satisfies Meta<typeof RevisionDiffView>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Commit: Story = {
  render: () => <Seeded scenario={{}} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("Commit a41c9e2 · Retry once when the provider times out")).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Whole lane diff" })).toBeVisible();
  }
};

export const Stash: Story = {
  render: () => <Seeded scenario={{}} kind="stash" sha={stashSha} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("Stash · WIP: provider fake with timeouts")).toBeVisible();
  }
};

export const CommitGone: Story = {
  render: () => <Seeded scenario={{ history: { ...history, commits: [] } }} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("This commit isn't in the lane anymore")).toBeVisible();
  }
};

export const Loading: Story = {
  render: () => <Seeded scenario={{ pending: true }} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("Loading the commit…")).toBeInTheDocument();
  }
};

export const LoadError: Story = {
  render: () => <Seeded scenario={{ failure: true }} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("The diff isn't available")).toBeVisible();
  }
};

export const CommitLight: Story = { ...Commit, globals: { theme: "light" } };

export const StashLight: Story = { ...Stash, globals: { theme: "light" } };

export const LoadErrorLight: Story = { ...LoadError, globals: { theme: "light" } };
