import type { StoryObj } from "@storybook/react-vite";
import { useEffect, useState } from "react";
import { expect, userEvent, within } from "storybook/test";
import { ApiError } from "../../../api/apiError";
import type { ApiClient } from "../../../api/apiClient";
import type { AgentCatalog, AgentCatalogEntry } from "../../../api/types/agentCatalog";
import type { Repository } from "../../../api/types/repositories";
import type { Settings } from "../../../api/types/settings";
import { agentCatalogStore, initialAgentCatalogState, type AgentCatalogState } from "../../../domain/agentCatalog/agentCatalogStore";
import { requestedSettingsTabStore, type SettingsTab } from "../../../domain/settings/settingsNavigation";
import { hostStore, repositoriesStore, settingsStore } from "../../../state/stores";
import { agentCatalog, catalogAgent, codexAgent, repository, settings } from "../../../test/fixtures";
import { SettingsView } from "../SettingsView";

type Story = StoryObj<typeof SettingsView>;

type CatalogMode = "loaded" | "loading" | "error";

interface Scenario {
  tab: SettingsTab;
  agents: AgentCatalogEntry[];
  tools: AgentCatalog["tools"];
  catalog: CatalogMode;
  repositories: Repository[];
  settings: Settings;
  rejectSettings: ApiError | null;
}

const minute = 60_000;

export function ago(ms: number): string {
  return new Date(Date.now() - ms).toISOString();
}

function checked<T extends AgentCatalogEntry>(agent: T): T {
  return { ...agent, readiness: { ...agent.readiness, checkedAt: ago(2 * minute) } };
}

const readyAgents = [checked(catalogAgent()), checked(codexAgent())];

export const problemAgents: AgentCatalogEntry[] = [
  checked(catalogAgent()),
  checked(
    codexAgent({
      readiness: {
        ...codexAgent().readiness,
        state: "Warning",
        warnings: [
          { kind: "ApiKeyBilling", message: { code: "Readiness.ApiKeyBilling", text: "Codex uses an API key. Usage is billed to that key.", values: { agent: "Codex" } } }
        ]
      },
      hooks: {
        status: "Outdated",
        message: { code: "Hooks.VersionMismatch", text: "Installed 0.4.0, expected 0.5.0.", values: { installed: "0.4.0", expected: "0.5.0" } }
      }
    })
  ),
  checked(
    catalogAgent({
      agentId: "gemini",
      displayName: "Gemini CLI",
      readiness: {
        ...catalogAgent().readiness,
        state: "NotReady",
        failedStep: "Executable",
        message: { code: "Readiness.NotFound", text: "Gemini CLI was not found. Install it, then check again.", values: { agent: "Gemini CLI" } },
        executablePath: null,
        version: null
      },
      hooks: { status: "CliMissing", message: { code: "Hooks.CliMissing", text: "The gemini command was not found.", values: { command: "gemini" } } }
    })
  ),
  checked(
    catalogAgent({
      agentId: "aider",
      displayName: "Aider",
      readiness: {
        ...catalogAgent().readiness,
        state: "CheckFailed",
        failedStep: "Version",
        message: { code: "Readiness.VersionUnreadable", text: "Aider did not report its version. Check again.", values: { agent: "Aider" } },
        version: null
      },
      hooks: { status: "Untrusted", message: null }
    })
  )
];

const baseScenario: Scenario = {
  tab: "workspace",
  agents: readyAgents,
  tools: agentCatalog().tools,
  catalog: "loaded",
  repositories: [
    repository({ id: "repo-1", name: "laneforge", path: "/Users/dev/code/laneforge", baseBranch: "main" }),
    repository({ id: "repo-2", name: "website", path: "/Users/dev/code/website", baseBranch: "main" })
  ],
  settings: settings({
    agents: [{ agentId: "claude-code", executablePath: "/Users/dev/.local/bin/claude" }]
  }),
  rejectSettings: null
};

export function never<T>(): Promise<T> {
  return new Promise<T>(() => undefined);
}

function buildClient(scenario: Scenario): ApiClient {
  return {
    getEditors: async () => ({
      editors: [
        { id: "vscode", name: "Visual Studio Code" },
        { id: "zed", name: "Zed" }
      ]
    }),
    getAgentCatalog: () => never(),
    updateSettings: async (request: Partial<Settings>) => {
      if (scenario.rejectSettings) {
        throw scenario.rejectSettings;
      }
      return { ...scenario.settings, ...request };
    },
    checkAgent: async (agentId: string) => scenario.agents.find((agent) => agent.agentId === agentId)
  } as unknown as ApiClient;
}

function catalogState(scenario: Scenario): AgentCatalogState {
  switch (scenario.catalog) {
    case "loading":
      return { ...initialAgentCatalogState, loading: true };
    case "error":
      return { ...initialAgentCatalogState, error: "The host did not answer. Agent status could not be loaded." };
    default:
      return { ...initialAgentCatalogState, loaded: true, catalog: agentCatalog({ agents: scenario.agents, tools: scenario.tools }) };
  }
}

function seed(scenario: Scenario) {
  hostStore.set({ kind: "connected", client: buildClient(scenario), streamConnected: true });
  repositoriesStore.set(scenario.repositories);
  settingsStore.set(scenario.settings);
  agentCatalogStore.set(catalogState(scenario));
  requestedSettingsTabStore.set(scenario.tab);
}

function reset() {
  hostStore.set({ kind: "starting" });
  repositoriesStore.set([]);
  settingsStore.set(null);
  agentCatalogStore.set(initialAgentCatalogState);
  requestedSettingsTabStore.set(null);
}

function Seeded({ scenario }: { scenario: Scenario }) {
  useState(() => seed(scenario));
  useEffect(() => reset, []);
  return (
    <div className="h-[760px]">
      <SettingsView />
    </div>
  );
}

export function renderScenario(overrides: Partial<Scenario>) {
  return <Seeded scenario={{ ...baseScenario, ...overrides }} />;
}

export function infoHint(tab: SettingsTab, subject: string, text: RegExp): Story {
  return {
    render: () => renderScenario({ tab }),
    play: async ({ canvasElement }) => {
      const canvas = within(canvasElement);
      await userEvent.hover(await canvas.findByRole("button", { name: `About ${subject}` }));
      const body = within(canvasElement.ownerDocument.body);
      await expect(await body.findByRole("tooltip")).toHaveTextContent(text);
    }
  };
}
