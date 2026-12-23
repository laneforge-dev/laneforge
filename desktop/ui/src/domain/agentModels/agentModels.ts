import { useEffect, useState } from "react";
import type { AgentEffort } from "../../api/types/agents";
import type { AgentModels } from "../../api/types/agentCatalog";
import type { Settings } from "../../api/types/settings";
import { t, type MessageKey } from "@/i18n";
import { createStore, useStore } from "../../state/createStore";
import { hostStore, requireClient, settingsStore } from "../../state/stores";
import { agentLabel, catalogAgents, useAgentCatalog } from "../agentCatalog/agentCatalogStore";
import { agentBlockReason } from "../agentCatalog/agentActionGuard";
import type { AgentCatalogEntry } from "../../api/types/agentCatalog";
import { toast } from "sonner";
import { useLastModelChoice } from "./lastModelChoice";

export { effortLevels } from "./effortLevels";

export interface ModelChoice {
  agentId: string;
  model: string | null;
  effort: AgentEffort | null;
}

interface AgentModelsState {
  agents: AgentModels[] | null;
  loading: boolean;
  refreshing: boolean;
}

export const agentModelsStore = createStore<AgentModelsState>({ agents: null, loading: false, refreshing: false });

let pending: Promise<void> | null = null;

export function loadAgentModels(): Promise<void> {
  if (pending) {
    return pending;
  }

  agentModelsStore.set((current) => ({ ...current, loading: true }));
  pending = (async () => {
    try {
      const response = await requireClient().getAgentModels();
      agentModelsStore.set((current) => ({ ...current, agents: response.agents, loading: false }));
    } catch {
      agentModelsStore.set((current) => ({ ...current, loading: false }));
    } finally {
      pending = null;
    }
  })();
  return pending;
}

export async function refreshAgentModels(): Promise<void> {
  if (agentModelsStore.get().refreshing) {
    return;
  }

  agentModelsStore.set((current) => ({ ...current, refreshing: true }));
  try {
    const response = await requireClient().refreshAgentModels();
    agentModelsStore.set((current) => ({ ...current, agents: response.agents }));
    const failed = response.failedAgents ?? [];
    if (failed.length > 0) {
      toast.error(t("agentModel.reloadFailed"), { description: failed.map((agentId) => agentLabel(agentId)).join(", ") });
    }
  } catch {
    toast.error(t("agentModel.reloadFailed"));
  } finally {
    agentModelsStore.set((current) => ({ ...current, refreshing: false }));
  }
}

export function useAgentModels(): AgentModels[] {
  const state = useStore(agentModelsStore);
  const connected = useStore(hostStore).kind === "connected";

  useEffect(() => {
    const current = agentModelsStore.get();
    if (connected && current.agents === null && !current.loading) {
      void loadAgentModels();
    }
  }, [connected]);

  return state.agents ?? [];
}

export function modelsOf(agentId: string, agents: AgentModels[]): AgentModels | undefined {
  return agents.find((entry) => entry.agentId === agentId);
}

export function supportedEfforts(choice: ModelChoice, agents: AgentModels[]): AgentEffort[] {
  const entry = modelsOf(choice.agentId, agents);
  if (!entry) {
    return [];
  }

  if (choice.model === null) {
    return entry.defaultEffortLevels;
  }

  return entry.models.find((model) => model.id === choice.model)?.effortLevels ?? [];
}

export function withModel(choice: ModelChoice, agentId: string, model: string | null, agents: AgentModels[]): ModelChoice {
  const next: ModelChoice = { agentId, model, effort: choice.effort };
  return next.effort !== null && supportedEfforts(next, agents).includes(next.effort) ? next : { ...next, effort: null };
}

const claudeModelId = /^claude-(fable|opus|sonnet|haiku)-(\d+)(?:-(\d{1,2}))?(?:-\d{8})?(?:\[[^\]]*\])?$/i;
const legacyClaudeModelId = /^claude-(\d+)(?:-(\d{1,2}))?-(opus|sonnet|haiku)(?:-\d{8})?$/i;

function capitalized(value: string): string {
  return value.charAt(0).toUpperCase() + value.slice(1).toLowerCase();
}

function formattedModelId(modelId: string): string {
  const current = claudeModelId.exec(modelId);
  if (current) {
    return `${capitalized(current[1])} ${current[3] ? `${current[2]}.${current[3]}` : current[2]}`;
  }

  const legacy = legacyClaudeModelId.exec(modelId);
  if (legacy) {
    return `${capitalized(legacy[3])} ${legacy[2] ? `${legacy[1]}.${legacy[2]}` : legacy[1]}`;
  }

  return modelId;
}

export function modelDisplayName(modelId: string, agents: AgentModels[] | null = agentModelsStore.get().agents): string {
  const known = (agents ?? []).flatMap((agent) => agent.models).find((model) => model.id === modelId);
  return known?.displayName ?? formattedModelId(modelId);
}

export function modelName(choice: ModelChoice, agents: AgentModels[]): string {
  if (choice.model === null) {
    return t("agentModel.default");
  }

  return modelsOf(choice.agentId, agents)?.models.find((model) => model.id === choice.model)?.displayName ?? formattedModelId(choice.model);
}

const effortKeys: Record<AgentEffort, MessageKey> = {
  low: "agentModel.effort.low",
  medium: "agentModel.effort.medium",
  high: "agentModel.effort.high",
  max: "agentModel.effort.max"
};

export function sessionModelName(session: { agentId: string; model?: string | null }, agents: AgentModels[]): string | null {
  return session.model ? modelName({ agentId: session.agentId, model: session.model, effort: null }, agents) : null;
}

export function effortLabel(effort: AgentEffort): string {
  return t(effortKeys[effort]);
}

export function defaultChoice(agentId: string, settings: Settings | null): ModelChoice {
  const saved = settings?.agentModels?.find((entry) => entry.agentId === agentId);
  return { agentId, model: saved?.model ?? null, effort: saved?.effort ?? null };
}

export function choiceRequest(choice: ModelChoice): { model?: string; effort?: AgentEffort } {
  return {
    ...(choice.model !== null && { model: choice.model }),
    ...(choice.effort !== null && { effort: choice.effort })
  };
}

export function initialChoice(agents: AgentCatalogEntry[], settings: Settings | null, remembered: ModelChoice | null = null): ModelChoice {
  const lastUsed = settings?.lastUsed;
  const ready = agents.filter((agent) => agentBlockReason(agent) === null);
  if (remembered && ready.some((agent) => agent.agentId === remembered.agentId)) {
    return remembered;
  }
  if (lastUsed && ready.some((agent) => agent.agentId === lastUsed.agentId)) {
    return { agentId: lastUsed.agentId, model: lastUsed.model, effort: lastUsed.effort };
  }

  const fallback = ready[0]?.agentId ?? agents[0]?.agentId ?? lastUsed?.agentId ?? "";
  return defaultChoice(fallback, settings);
}

interface ModelChoiceState {
  choice: ModelChoice;
  setChoice: (choice: ModelChoice) => void;
  reset: () => void;
}

export function useModelChoice(): ModelChoiceState {
  const settings = useStore(settingsStore);
  const agents = catalogAgents(useAgentCatalog());
  const remembered = useLastModelChoice();
  const [chosen, setChosen] = useState<ModelChoice | null>(null);
  return {
    choice: chosen ?? initialChoice(agents, settings, remembered),
    setChoice: setChosen,
    reset: () => setChosen(null)
  };
}
