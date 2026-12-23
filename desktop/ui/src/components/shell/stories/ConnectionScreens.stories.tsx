import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, waitFor, within } from "storybook/test";
import { t } from "@/i18n";
import { ReconnectOverlay } from "../ReconnectOverlay";
import { StartFailedScreen, StartingScreen } from "../StartingScreen";

const meta = {
  title: "App/Shell/Connection screens",
  component: StartingScreen,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component:
          "Start splash and reconnect overlay. The splash shows the shell skeleton with a thin running stripe after one second. The reconnect overlay blocks the window, centers a card with the offline time and a running stripe, and has no buttons."
      }
    }
  },
  render: () => (
    <div className="h-[520px]">
      <StartingScreen />
    </div>
  )
} satisfies Meta<typeof StartingScreen>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Starting: Story = {
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByRole("status")).toHaveTextContent("Starting Laneforge…");
  }
};

export const Failed: Story = {
  render: () => (
    <div className="h-[520px]">
      <StartFailedScreen message={t("host.loadFailed")} recovery="retry" onRetry={() => undefined} onQuit={() => undefined} />
    </div>
  ),
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByRole("alert")).toHaveTextContent("Laneforge couldn't start");
    await expect(within(canvasElement).getByRole("button", { name: "Try again" })).toBeInTheDocument();
  }
};

export const HostStopped: Story = {
  render: () => (
    <div className="h-[520px]">
      <StartFailedScreen message={t("host.stopped")} recovery="restart" onRetry={() => undefined} onQuit={() => undefined} />
    </div>
  ),
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByRole("alert")).toHaveTextContent("Laneforge stopped working");
  }
};

export const Reconnecting: Story = {
  render: () => (
    <div className="h-[520px]">
      <StartingScreen />
      <ReconnectOverlay />
    </div>
  ),
  play: async ({ canvasElement }) => {
    const body = within(canvasElement.ownerDocument.body);
    await waitFor(() => expect(body.getByRole("alertdialog", { name: "Reconnecting to Laneforge" })).toBeVisible());
    await expect(body.queryByRole("button")).toBeNull();
  }
};
