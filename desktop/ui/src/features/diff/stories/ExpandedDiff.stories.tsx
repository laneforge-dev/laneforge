import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect, useState } from "react";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { useRoute } from "../../../router/useRoute";
import { DiffView } from "../DiffView";
import { expandedDiffModeKey } from "../expandedDiffMode";
import { resetDiff, seedDiff } from "./diffStoryData";

function Routed() {
  useState(() => {
    window.localStorage.removeItem(expandedDiffModeKey);
    window.location.hash = "#/repositories/repo-1/lanes/lane-1?view=diff&path=src%2Fauth%2FtokenRefresh.ts";
    seedDiff({});
  });
  useEffect(
    () => () => {
      resetDiff();
      window.location.hash = "";
    },
    []
  );
  const route = useRoute();
  return (
    <div className="h-[760px]">
      <DiffView repositoryId="repo-1" laneId="lane-1" path={route.name === "lane" ? route.path : null} />
    </div>
  );
}

const meta = {
  title: "App/Lane/Changes/Expanded diff",
  component: DiffView,
  args: { repositoryId: "repo-1", laneId: "lane-1", path: null },
  parameters: {
    layout: "fullscreen",
    a11y: { context: { exclude: [".monaco-editor"] } },
    docs: {
      description: {
        component:
          "Full-window diff opened from the lane diff with the expand button or ⇧⌘↵: file list, Unified or Side by side Monaco diff, file (J/K) and change (N/P) navigation. Esc returns to the compact view."
      }
    }
  }
} satisfies Meta<typeof DiffView>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Expanded: Story = {
  render: () => <Routed />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const page = within(canvasElement.ownerDocument.body);
    await userEvent.click(await canvas.findByRole("button", { name: "Expand diff" }));
    const dialog = within(await page.findByTestId("expanded-diff"));
    await expect(dialog.getByRole("heading", { name: "OAuth refresh" })).toBeVisible();
    await expect(dialog.getByRole("radio", { name: "Side by side" })).toBeChecked();
    await expect(await dialog.findByRole("region", { name: "Expanded changes in src/auth/tokenRefresh.ts" }, { timeout: 10_000 })).toBeVisible();
    await waitFor(() => expect(dialog.getByTestId("expanded-diff-change-counter")).not.toHaveTextContent(/^0 \//), { timeout: 10_000 });

    await userEvent.click(dialog.getByRole("radio", { name: "Unified" }));
    await expect(dialog.getByRole("radio", { name: "Unified" })).toBeChecked();
    await userEvent.click(dialog.getByRole("radio", { name: "Side by side" }));

    const counter = dialog.getByTestId("expanded-diff-file-counter");
    const start = counter.textContent;
    await userEvent.keyboard("j");
    await waitFor(() => expect(counter.textContent).not.toBe(start));
    await userEvent.keyboard("k");
    await waitFor(() => expect(counter.textContent).toBe(start));
  }
};

export const ExpandedLight: Story = { ...Expanded, globals: { theme: "light" } };
