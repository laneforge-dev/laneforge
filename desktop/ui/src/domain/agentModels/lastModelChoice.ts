import type { AgentEffort } from "../../api/types/agents";
import { createStore, useStore } from "../../state/createStore";
import type { ModelChoice } from "./agentModels";
import { effortLevels } from "./effortLevels";

export const lastModelChoiceKey = "laneforge.agentModel.last";

function parsed(raw: string | null): ModelChoice | null {
  if (raw === null) {
    return null;
  }
  try {
    const value: unknown = JSON.parse(raw);
    if (typeof value !== "object" || value === null) {
      return null;
    }
    const { agentId, model, effort } = value as Record<string, unknown>;
    if (typeof agentId !== "string" || agentId === "" || (model !== null && typeof model !== "string")) {
      return null;
    }
    const knownEffort = typeof effort === "string" && effortLevels.includes(effort as AgentEffort) ? (effort as AgentEffort) : null;
    return { agentId, model, effort: knownEffort };
  } catch {
    return null;
  }
}

function stored(): ModelChoice | null {
  try {
    return parsed(window.localStorage.getItem(lastModelChoiceKey));
  } catch {
    return null;
  }
}

const lastModelChoiceStore = createStore<ModelChoice | null>(stored());

export function lastModelChoice(): ModelChoice | null {
  return lastModelChoiceStore.get();
}

export function useLastModelChoice(): ModelChoice | null {
  return useStore(lastModelChoiceStore);
}

export function rememberModelChoice(choice: ModelChoice): void {
  const next: ModelChoice = { agentId: choice.agentId, model: choice.model, effort: choice.effort };
  lastModelChoiceStore.set(next);
  try {
    window.localStorage.setItem(lastModelChoiceKey, JSON.stringify(next));
  } catch {
    return;
  }
}

export function forgetModelChoice(): void {
  lastModelChoiceStore.set(null);
  try {
    window.localStorage.removeItem(lastModelChoiceKey);
  } catch {
    return;
  }
}

export function sameChoice(left: ModelChoice, right: ModelChoice): boolean {
  return left.agentId === right.agentId && left.model === right.model && left.effort === right.effort;
}
