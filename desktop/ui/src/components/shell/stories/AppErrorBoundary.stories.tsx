import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, within } from "storybook/test";
import { AppErrorBoundary } from "../AppErrorBoundary";

function BrokenPage(): never {
  throw new Error("Cannot read properties of undefined (reading 'lanes')");
}

const meta = {
  title: "App/Shell/Error boundary",
  component: AppErrorBoundary,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component: "Last-resort screen when a page throws while rendering. Offers a way back to Home and a full reload; the error goes to the console."
      }
    }
  },
  args: { children: null },
  render: () => (
    <AppErrorBoundary>
      <BrokenPage />
    </AppErrorBoundary>
  )
} satisfies Meta<typeof AppErrorBoundary>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Crashed: Story = {
  beforeEach: () => {
    const original = console.error;
    console.error = () => undefined;
    return () => {
      console.error = original;
    };
  },
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("alert")).toHaveTextContent("Something went wrong");
    await expect(canvas.getByRole("button", { name: "Reload" })).toBeVisible();
  }
};

export const CrashedLight: Story = { ...Crashed, globals: { theme: "light" } };
