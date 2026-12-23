import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect, useState } from "react";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { AgentModelPicker } from "../AgentModelPicker";
import { agentModelsStore, type ModelChoice } from "../../../domain/agentModels/agentModels";
import { forgetModelChoice, rememberModelChoice } from "../../../domain/agentModels/lastModelChoice";
import { agentCatalog, agentModels } from "../../../test/fixtures";
import { agentCatalogStore, initialAgentCatalogState } from "../../../domain/agentCatalog/agentCatalogStore";

function Seeded({ initial, agentIds, defaultOpen, refreshing = false, remembered = null, lockedAgentId }: { initial: ModelChoice; agentIds?: string[]; defaultOpen?: boolean; refreshing?: boolean; remembered?: ModelChoice | null; lockedAgentId?: string }) {
  const [value, setValue] = useState(initial);
  const [ready, setReady] = useState(false);
  useState(() => (remembered ? rememberModelChoice(remembered) : forgetModelChoice()));
  useEffect(() => {
    Element.prototype.scrollIntoView ??= () => undefined;
    agentModelsStore.set({ agents: agentModels(), loading: false, refreshing });
    agentCatalogStore.set({ ...initialAgentCatalogState, catalog: agentCatalog(), loaded: true });
    setReady(true);
    return () => agentModelsStore.set({ agents: agentModels(), loading: false, refreshing: false });
  }, [refreshing]);
  return ready ? (
    <div className="grid min-h-[460px] place-items-start p-6">
      <AgentModelPicker value={value} agentIds={agentIds?.length ? agentIds : undefined} onChange={setValue} side="bottom" defaultOpen={defaultOpen} lockedAgentId={lockedAgentId} />
    </div>
  ) : null;
}

const meta = {
  title: "App/Lane/Chat/Model picker",
  component: AgentModelPicker,
  args: { value: { agentId: "claude-code", model: null, effort: null }, onChange: () => undefined },
  render: (args) => <Seeded initial={args.value} agentIds={args.agentIds} defaultOpen={args.defaultOpen} />,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component:
          "Chip that picks agent and model together. The menu starts with Default, the last model picked anywhere, then one row per agent that opens a submenu of its models. The footer names the current model and effort and shows a dot slider for reasoning effort when the model supports it. Arrow keys move through rows, ArrowRight opens a submenu, Enter picks, Left and Right change effort."
      }
    }
  }
} satisfies Meta<typeof AgentModelPicker>;

export default meta;
type Story = StoryObj<typeof meta>;

function body(canvasElement: HTMLElement) {
  return within(canvasElement.ownerDocument.body);
}

export const Closed: Story = {
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByTestId("agent-model-picker")).toHaveTextContent("Claude");
    await expect(canvas.getByTestId("agent-model-picker")).toHaveAccessibleName("Agent and model: Claude · Default");
  }
};

export const ClosedLight: Story = { ...Closed, globals: { theme: "light" } };

export const Open: Story = {
  args: { value: { agentId: "claude-code", model: "opus", effort: "high" }, onChange: () => undefined, defaultOpen: true },
  play: async ({ canvasElement }) => {
    const page = body(canvasElement);
    const menu = await page.findByRole("dialog", { name: "Agents and models" });
    await waitFor(() => expect(menu).toBeVisible());
    await expect(within(menu).getByRole("menuitemradio", { name: /^Default/ })).toHaveTextContent("DefaultClaude");
    await expect(within(menu).getByRole("menuitem", { name: "Codex" })).toBeInTheDocument();
    await expect(within(menu).getByText("Opus 5.5")).toBeInTheDocument();
    await expect(within(menu).getByText("High")).toBeInTheDocument();
    await waitFor(() => expect(page.getByRole("slider", { name: "Reasoning effort" })).toBeVisible());
  }
};

export const OpenLight: Story = { ...Open, globals: { theme: "light" } };

export const RememberedDefault: Story = {
  args: { value: { agentId: "codex", model: "gpt-6-luna", effort: "high" }, onChange: () => undefined, defaultOpen: true },
  render: (args) => <Seeded initial={args.value} defaultOpen={args.defaultOpen} remembered={{ agentId: "codex", model: "gpt-6-luna", effort: "high" }} />,
  play: async ({ canvasElement }) => {
    const menu = await body(canvasElement).findByRole("dialog", { name: "Agents and models" });
    const defaultRow = within(menu).getByRole("menuitemradio", { name: /^Default/ });
    await expect(defaultRow).toHaveTextContent("GPT-6-Luna · Codex");
    await expect(defaultRow).toHaveAttribute("aria-checked", "true");
  }
};

export const RememberedDefaultLight: Story = { ...RememberedDefault, globals: { theme: "light" } };

export const AgentSubmenu: Story = {
  args: { value: { agentId: "codex", model: "gpt-6-luna", effort: null }, onChange: () => undefined, defaultOpen: true },
  play: async ({ canvasElement }) => {
    const page = body(canvasElement);
    const menu = await page.findByRole("dialog", { name: "Agents and models" });
    await expect(within(menu).getAllByRole("menuitem").map((item) => item.textContent)).toEqual(["Claude", "Codex", "Reload models"]);
    await userEvent.click(within(menu).getByRole("menuitem", { name: "Codex" }));
    const codex = await page.findByRole("menu", { name: "Codex" });
    await expect(within(codex).getAllByRole("menuitemradio").map((item) => item.textContent)).toEqual(["GPT-6.3-Astra", "GPT-6-Luna"]);
    await expect(within(codex).getByRole("menuitemradio", { name: "GPT-6-Luna" })).toHaveAttribute("aria-checked", "true");
  }
};

export const AgentSubmenuLight: Story = { ...AgentSubmenu, globals: { theme: "light" } };

export const EffortLevels: Story = {
  args: { value: { agentId: "claude-code", model: "opus", effort: "medium" }, onChange: () => undefined, defaultOpen: true },
  play: async ({ canvasElement }) => {
    const page = body(canvasElement);
    const slider = await page.findByRole("slider", { name: "Reasoning effort" });
    await expect([...slider.querySelectorAll("[data-level]")].map((dot) => dot.getAttribute("data-level"))).toEqual(["low", "medium", "high", "max"]);
    await expect(slider).toHaveAttribute("aria-valuetext", "Medium");
    await userEvent.click(slider.querySelector('[data-level="max"]')!);
    await expect(slider).toHaveAttribute("aria-valuetext", "Max");
    await expect(page.getByRole("dialog", { name: "Agents and models" })).toBeVisible();
  }
};

export const EffortLevelsLight: Story = { ...EffortLevels, globals: { theme: "light" } };

export const FewerEffortLevels: Story = {
  args: { value: { agentId: "claude-code", model: "sonnet", effort: "high" }, onChange: () => undefined, defaultOpen: true },
  play: async ({ canvasElement }) => {
    const slider = await body(canvasElement).findByRole("slider", { name: "Reasoning effort" });
    await expect([...slider.querySelectorAll("[data-level]")].map((dot) => dot.getAttribute("data-level"))).toEqual(["low", "medium", "high"]);
  }
};

export const FewerEffortLevelsLight: Story = { ...FewerEffortLevels, globals: { theme: "light" } };

export const WithoutEffort: Story = {
  args: { value: { agentId: "claude-code", model: "haiku", effort: null }, onChange: () => undefined, defaultOpen: true },
  play: async ({ canvasElement }) => {
    const page = body(canvasElement);
    const menu = await page.findByRole("dialog", { name: "Agents and models" });
    await expect(within(menu).getByText("Haiku 5.5")).toBeInTheDocument();
    await expect(page.queryByRole("slider", { name: "Reasoning effort" })).not.toBeInTheDocument();
  }
};

export const WithoutEffortLight: Story = { ...WithoutEffort, globals: { theme: "light" } };

export const KeyboardSelection: Story = {
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const page = body(canvasElement);
    const trigger = await canvas.findByTestId("agent-model-picker");
    await userEvent.click(trigger);
    await page.findByRole("dialog", { name: "Agents and models" });
    await userEvent.keyboard("{ArrowDown}{ArrowDown}");
    await waitFor(() => expect(page.getByRole("menuitem", { name: "Claude" })).toHaveFocus());
    await userEvent.keyboard("{ArrowRight}");
    await waitFor(() => expect(page.getByRole("menuitemradio", { name: "Opus 5.5" })).toHaveFocus());
    await userEvent.keyboard("{ArrowDown}{Enter}");
    await waitFor(() => expect(page.queryByRole("dialog", { name: "Agents and models" })).not.toBeInTheDocument());
    await expect(trigger).toHaveTextContent("Sonnet 5.5");
  }
};

export const KeyboardSelectionLight: Story = { ...KeyboardSelection, globals: { theme: "light" } };

export const ReloadingModels: Story = {
  args: { defaultOpen: true },
  render: (args) => <Seeded initial={args.value} defaultOpen={args.defaultOpen} refreshing />,
  play: async ({ canvasElement }) => {
    const reload = await body(canvasElement).findByRole("menuitem", { name: "Reload models" });
    await expect(reload).toHaveAttribute("aria-disabled", "true");
    await expect(reload).toHaveAttribute("aria-busy", "true");
  }
};

export const ReloadingModelsLight: Story = { ...ReloadingModels, globals: { theme: "light" } };

export const ComposerSingleAgent: Story = {
  args: { value: { agentId: "codex", model: "gpt-6-luna", effort: null }, onChange: () => undefined, agentIds: ["codex"], defaultOpen: true },
  play: async ({ canvasElement }) => {
    const menu = await body(canvasElement).findByRole("dialog", { name: "Agents and models" });
    await expect(within(menu).getAllByRole("menuitem").map((item) => item.textContent)).toEqual(["Codex", "Reload models"]);
  }
};

export const ComposerRunningSession: Story = {
  args: { value: { agentId: "codex", model: "gpt-6-luna", effort: "high" }, onChange: () => undefined, defaultOpen: true },
  render: (args) => <Seeded initial={args.value} defaultOpen={args.defaultOpen} lockedAgentId="codex" />,
  play: async ({ canvasElement }) => {
    const menu = await body(canvasElement).findByRole("dialog", { name: "Agents and models" });
    await expect(within(menu).getByRole("menuitem", { name: "Claude" })).toHaveAttribute("aria-disabled", "true");
    await expect(within(menu).getByRole("menuitem", { name: "Codex" })).not.toHaveAttribute("aria-disabled");
  }
};

export const ComposerRunningSessionLight: Story = { ...ComposerRunningSession, globals: { theme: "light" } };

export const ComposerSingleAgentLight: Story = { ...ComposerSingleAgent, globals: { theme: "light" } };

