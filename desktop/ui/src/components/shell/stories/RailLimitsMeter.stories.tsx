import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect, useState } from "react";
import { expect, userEvent, within } from "storybook/test";
import type { ApiClient } from "../../../api/apiClient";
import type { UsageLimitsSnapshot } from "../../../api/types/usageLimits";
import { agentCatalogStore, initialAgentCatalogState } from "../../../domain/agentCatalog/agentCatalogStore";
import { limitWindow, limitsSnapshot } from "../../../domain/usageLimits/usageLimitFixtures";
import { initialUsageLimitsState, usageLimitsStore } from "../../../domain/usageLimits/usageLimitsStore";
import { limitsPanelStore } from "../../../state/limitsPanel";
import { hostStore } from "../../../state/stores";
import { agentCatalog, catalogAgent, codexAgent } from "../../../test/fixtures";
import { RailLimitsMeter } from "../RailLimitsMeter";

const minute = 60_000;
const hour = 60 * minute;

function inFuture(ms: number): string {
  return new Date(Date.now() + ms).toISOString();
}

function inPast(ms: number): string {
  return new Date(Date.now() - ms).toISOString();
}

const claude: UsageLimitsSnapshot = limitsSnapshot({
  plan: "max",
  fetchedAt: inPast(3 * minute),
  refreshedAt: inPast(3 * minute),
  windows: [
    limitWindow({ usedPercent: 81, resetsAt: inFuture(2 * hour + 10 * minute) }),
    limitWindow({ id: "weekly", kind: "Weekly", label: "Weekly", usedPercent: 40, resetsAt: inFuture(71 * hour), windowMinutes: 10080 }),
    limitWindow({ id: "weekly-fable", kind: "WeeklyModel", label: "Weekly · Fable", usedPercent: 22, resetsAt: inFuture(71 * hour), windowMinutes: 10080 })
  ]
});

const codex: UsageLimitsSnapshot = limitsSnapshot({
  agentId: "codex",
  plan: "plus",
  fetchedAt: inPast(5 * minute),
  windows: [
    limitWindow({ id: "codex-session", usedPercent: 94, resetsAt: inFuture(40 * minute) }),
    limitWindow({ id: "codex-weekly", kind: "Weekly", label: "Weekly", usedPercent: 63, resetsAt: inFuture(4 * 24 * hour), windowMinutes: 10080 })
  ],
  credits: { hasCredits: true, unlimited: false, balance: "12.50" }
});

function Seeded({ agents }: { agents: UsageLimitsSnapshot[] }) {
  useState(() => {
    const client = {
      getUsageLimits: async () => ({ agents }),
      refreshUsageLimits: async () => ({ agents })
    } as unknown as ApiClient;
    limitsPanelStore.set(false);
    hostStore.set({ kind: "connected", client, streamConnected: true });
    agentCatalogStore.set({ ...initialAgentCatalogState, loaded: true, catalog: agentCatalog({ agents: [catalogAgent(), codexAgent()] }) });
    usageLimitsStore.set({ ...initialUsageLimitsState, agents, loaded: true });
  });
  useEffect(
    () => () => {
      limitsPanelStore.set(false);
      hostStore.set({ kind: "starting" });
      agentCatalogStore.set(initialAgentCatalogState);
      usageLimitsStore.set(initialUsageLimitsState);
    },
    []
  );
  return (
    <div className="flex h-[640px] w-[240px] items-end bg-bg p-2.5">
      <RailLimitsMeter />
    </div>
  );
}

const meta = {
  title: "App/Shell/Rail limits meter",
  component: RailLimitsMeter,
  parameters: {
    layout: "padded",
    docs: {
      description: {
        component:
          "Limits item at the bottom of the main rail. Its icon turns to the warning colour when the tightest current window runs high; a click, G U or the command menu opens the limits panel: one card per agent with its plan, state, windows, reset times and its own refresh. Esc closes it and focus returns to the item. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof RailLimitsMeter>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Closed: Story = {
  render: () => <Seeded agents={[claude, codex]} />,
  play: async ({ canvasElement }) => {
    const meter = await within(canvasElement).findByRole("button", { name: "Limits, 94% used" });
    await expect(meter).toHaveAttribute("data-severity", "danger");
  }
};

export const ClosedLight: Story = { ...Closed, globals: { theme: "light" } };

export const Open: Story = {
  render: () => <Seeded agents={[claude, codex]} />,
  play: async ({ canvasElement }) => {
    const body = within(canvasElement.ownerDocument.body);
    const meter = await within(canvasElement).findByRole("button", { name: /^Limits/ });
    await userEvent.click(meter);
    const panel = await body.findByRole("dialog", { name: "Limits" });
    await expect(within(panel).getByRole("region", { name: "Claude" })).toHaveTextContent("Weekly · Fable");
    await expect(within(panel).getByRole("region", { name: "Codex" })).toHaveTextContent("Weekly");
    await userEvent.keyboard("{Escape}");
    await expect(body.queryByRole("dialog", { name: "Limits" })).toBeNull();
    await expect(meter).toHaveFocus();
  }
};

export const OpenLight: Story = { ...Open, globals: { theme: "light" } };

export const WithoutLimits: Story = {
  render: () => <Seeded agents={[]} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByRole("button", { name: "Limits" })).toBeVisible();
  }
};
