import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect } from "react";
import { expect, userEvent, within } from "storybook/test";
import { ShortcutsDialog } from "../ShortcutsDialog";
import { shortcutsDialogStore } from "../../../state/shortcutsDialog";

function Opened() {
  useEffect(() => {
    shortcutsDialogStore.set(true);
    return () => shortcutsDialogStore.set(false);
  }, []);
  return <ShortcutsDialog />;
}

const meta = {
  title: "App/Shell/Shortcuts",
  component: ShortcutsDialog,
  render: () => <Opened />,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "Keyboard shortcuts styled like the command launcher: a filter row, one grouped list and an Esc hint. Esc clears the filter first, then closes."
      }
    }
  }
} satisfies Meta<typeof ShortcutsDialog>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {
  play: async ({ canvasElement }) => {
    const body = within(canvasElement.ownerDocument.body);
    await expect(await body.findByRole("region", { name: "Go to" })).toBeVisible();
  }
};

export const Filtering: Story = {
  play: async ({ canvasElement }) => {
    const body = within(canvasElement.ownerDocument.body);
    const input = await body.findByPlaceholderText("Search shortcuts");
    await userEvent.type(input, "limits");
    await expect(body.getByText("Show limits")).toBeVisible();
    await expect(body.queryByRole("region", { name: "Create" })).toBeNull();
    await userEvent.clear(input);
    await expect(body.getByRole("region", { name: "Create" })).toBeVisible();
  }
};
