import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect, useState } from "react";
import { expect, userEvent, within } from "storybook/test";
import { closeRenameLane, openRenameLane } from "../../../domain/lanes/renameLane";
import { RenameLaneDialog } from "../RenameLaneDialog";

function Opened() {
  useState(() => openRenameLane({ repositoryId: "repo-1", laneId: "lane-1", name: "OAuth token refresh", branch: "lf/oauth-token-refresh" }));
  useEffect(() => closeRenameLane, []);
  return <RenameLaneDialog />;
}

const meta = {
  title: "App/Repositories/Dialogs/Rename lane",
  component: Opened,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "Renames a lane. Only the display name changes; the branch stays as it is and is shown in mono below the field."
      }
    }
  }
} satisfies Meta<typeof Opened>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  play: async ({ canvasElement }) => {
    const dialog = within(await within(canvasElement.ownerDocument.body).findByRole("dialog", { name: "Rename lane" }));
    await expect(dialog.getByLabelText("Name")).toHaveValue("OAuth token refresh");
    await expect(dialog.getByText("lf/oauth-token-refresh")).toBeVisible();
  }
};

export const DefaultLight: Story = { ...Default, globals: { theme: "light" } };

export const InvalidName: Story = {
  play: async ({ canvasElement }) => {
    const dialog = within(await within(canvasElement.ownerDocument.body).findByRole("dialog", { name: "Rename lane" }));
    await userEvent.clear(dialog.getByLabelText("Name"));
    await userEvent.click(dialog.getByRole("button", { name: "Rename" }));
    await expect(dialog.getByRole("alert")).toHaveTextContent("Enter a lane name.");
  }
};

export const InvalidNameLight: Story = { ...InvalidName, globals: { theme: "light" } };
