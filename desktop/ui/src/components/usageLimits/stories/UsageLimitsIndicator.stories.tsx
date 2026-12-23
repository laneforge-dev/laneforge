import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect, useState } from "react";
import { expect, userEvent, within } from "storybook/test";
import type { ApiClient } from "../../../api/apiClient";
import type { UsageLimitsSnapshot } from "../../../api/types/usageLimits";
import { agentCatalogStore, initialAgentCatalogState } from "../../../domain/agentCatalog/agentCatalogStore";
import { limitWindow, limitsSnapshot } from "../../../domain/usageLimits/usageLimitFixtures";
import { initialUsageLimitsState, usageLimitsStore } from "../../../domain/usageLimits/usageLimitsStore";
import { hostStore } from "../../../state/stores";
import { agentCatalog, catalogAgent, codexAgent } from "../../../test/fixtures";
import { UsageLimitsIndicator } from "../UsageLimitsIndicator";

const minute = 60_000;
const hour = 60 * minute;

function inFuture(ms: number): string {
  return new Date(Date.now() + ms).toISOString();
}

function inPast(ms: number): string {
  return new Date(Date.now() - ms).toISOString();
}

function claude(overrides: Partial<UsageLimitsSnapshot> = {}): UsageLimitsSnapshot {
  return limitsSnapshot({
    plan: "max",
    fetchedAt: inPast(3 * minute),
    refreshedAt: inPast(3 * minute),
    windows: [
      limitWindow({ usedPercent: 36, resetsAt: inFuture(2 * hour + 10 * minute) }),
      limitWindow({ id: "weekly", kind: "Weekly", label: "Weekly", usedPercent: 40, resetsAt: inFuture(71 * hour), windowMinutes: 10080 })
    ],
    ...overrides
  });
}

function Seeded({ agents, agentId = "claude-code" }: { agents: UsageLimitsSnapshot[]; agentId?: string }) {
  useState(() => {
    const client = { getUsageLimits: async () => ({ agents }), refreshUsageLimits: async () => ({ agents }) } as unknown as ApiClient;
    hostStore.set({ kind: "connected", client, streamConnected: true });
    agentCatalogStore.set({ ...initialAgentCatalogState, loaded: true, catalog: agentCatalog({ agents: [catalogAgent(), codexAgent()] }) });
    usageLimitsStore.set({ ...initialUsageLimitsState, agents, loaded: true });
  });
  useEffect(
    () => () => {
      hostStore.set({ kind: "starting" });
      agentCatalogStore.set(initialAgentCatalogState);
      usageLimitsStore.set(initialUsageLimitsState);
    },
    []
  );
  return <UsageLimitsIndicator agentId={agentId} />;
}

const meta = {
  title: "App/Lane/Chat/Usage limits",
  component: UsageLimitsIndicator,
  args: { agentId: "claude-code" },
  parameters: {
    docs: {
      description: {
        component:
          "Compact limit meters in the prompt boxes of the New lane field and the session composer. A click opens a popover above the indicator that lists every window with its reset time. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof UsageLimitsIndicator>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Normal: Story = {
  render: () => <Seeded agents={[claude()]} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByTestId("usage-limits-indicator")).toBeVisible();
  }
};

export const NormalLight: Story = { ...Normal, globals: { theme: "light" } };

export const DetailsOpen: Story = {
  render: () => <Seeded agents={[claude()]} />,
  play: async ({ canvasElement }) => {
    await userEvent.click(await within(canvasElement).findByTestId("usage-limits-indicator"));
    await expect(await within(canvasElement.ownerDocument.body).findByRole("dialog", { name: "Claude usage limits" })).toHaveTextContent("Claude usage limits");
  }
};

export const DetailsOpenLight: Story = { ...DetailsOpen, globals: { theme: "light" } };

export const NearLimit: Story = {
  render: () => (
    <Seeded
      agentId="codex"
      agents={[
        claude({
          agentId: "codex",
          plan: "plus",
          windows: [
            limitWindow({ id: "codex-session", usedPercent: 92, resetsAt: inFuture(40 * minute) }),
            limitWindow({ id: "codex-weekly", kind: "Weekly", label: "Weekly", usedPercent: 71, resetsAt: inFuture(4 * 24 * hour), windowMinutes: 10080 })
          ]
        })
      ]}
    />
  )
};

export const LimitReached: Story = {
  render: () => <Seeded agents={[claude({ limitReached: true, windows: [limitWindow({ usedPercent: 100, resetsAt: inFuture(25 * minute) })] })]} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByText("Limit reached")).toBeVisible();
  }
};

export const LimitReachedLight: Story = { ...LimitReached, globals: { theme: "light" } };

export const NotAvailable: Story = {
  render: () => <Seeded agents={[]} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByText("Limits n/a")).toBeVisible();
  }
};
