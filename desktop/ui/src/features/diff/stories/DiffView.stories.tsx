import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect, useState } from "react";
import { expect, waitFor, within } from "storybook/test";
import { DiffView } from "../DiffView";
import { laneFiles, resetDiff, seedDiff, type DiffScenario } from "./diffStoryData";

function Seeded({ scenario, path = null }: { scenario: DiffScenario; path?: string | null }) {
  useState(() => seedDiff(scenario));
  useEffect(() => resetDiff, []);
  return (
    <div className="h-[760px]">
      <DiffView repositoryId="repo-1" laneId="lane-1" path={path} onDiscard={() => undefined} />
    </div>
  );
}

const meta = {
  title: "App/Lane/Changes/Diff",
  component: DiffView,
  args: { repositoryId: "repo-1", laneId: "lane-1", path: null },
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component:
          "Changes of one lane against its base branch: file tree, commits and the Monaco diff. The radar store and the host client are mocked. Use the theme toolbar to check light and dark."
      }
    }
  }
} satisfies Meta<typeof DiffView>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Loaded: Story = {
  render: () => <Seeded scenario={{}} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("list", { name: "Changed files" })).toBeVisible();
    await expect(canvas.getByText(/7 files · against main/)).toBeVisible();
    await expect(canvas.queryByRole("button", { name: "Back to repository" })).toBeNull();
  }
};

export const SharedFile: Story = {
  render: () => <Seeded scenario={{ overlapping: true }} path="src/auth/tokenRefresh.ts" />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("This file also changed in Retry policy")).toBeVisible();
    await expect(canvas.getByText("1 shared file")).toBeVisible();
  }
};

export const BinaryFile: Story = {
  render: () => <Seeded scenario={{}} path="assets/provider-logo.png" />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("Binary file")).toBeVisible();
  }
};

export const TooLarge: Story = {
  render: () => <Seeded scenario={{}} path="pnpm-lock.yaml" />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("File too large")).toBeVisible();
  }
};

export const SingleFile: Story = {
  render: () => <Seeded scenario={{ files: laneFiles.slice(0, 1) }} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText(/1 file · against main/)).toBeVisible();
  }
};

export const AddedFile: Story = {
  parameters: { a11y: { context: { exclude: [".monaco-editor"] } } },
  render: () => <Seeded scenario={{}} path="test/auth/tokenRefresh.test.ts" />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("region", { name: /test\/auth\/tokenRefresh\.test\.ts/ })).toBeVisible();
    await waitFor(() => expect(canvasElement.querySelector(".line-insert")).not.toBeNull());
    await expect(canvasElement.querySelector(".line-delete")).toBeNull();
    await expect(canvasElement.querySelector(".monaco-diff-editor")).toBeNull();
  }
};

export const Empty: Story = {
  render: () => <Seeded scenario={{ files: [] }} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("No changes yet")).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Back to chat" })).toBeVisible();
  }
};

export const Loading: Story = {
  render: () => <Seeded scenario={{ pending: true }} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("Loading the diff for OAuth refresh…")).toBeInTheDocument();
  }
};

export const LoadError: Story = {
  render: () => <Seeded scenario={{ failure: true }} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("The diff isn't available")).toBeVisible();
    await expect(canvas.getByText("Lane lf/oauth-refresh was not found.")).toBeVisible();
  }
};

export const LoadedLight: Story = { ...Loaded, globals: { theme: "light" } };

export const SharedFileLight: Story = { ...SharedFile, globals: { theme: "light" } };

export const EmptyLight: Story = { ...Empty, globals: { theme: "light" } };

export const LoadErrorLight: Story = { ...LoadError, globals: { theme: "light" } };
