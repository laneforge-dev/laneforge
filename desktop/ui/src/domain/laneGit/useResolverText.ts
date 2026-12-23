import { t } from "@/i18n";
import { catalogAgents, useAgentCatalog, useAgentLabel } from "../agentCatalog/agentCatalogStore";
import { initialChoice, modelName, useAgentModels, type ModelChoice } from "../agentModels/agentModels";
import type { LaneEntry } from "../lanes/laneModel";
import { canStartIn } from "../lanes/newLane";
import { useStore } from "../../state/createStore";
import { settingsStore } from "../../state/stores";

export function useResolverText(lane: LaneEntry): string | null {
  const agentLabel = useAgentLabel();
  const models = useAgentModels();
  const catalog = catalogAgents(useAgentCatalog());
  const settings = useStore(settingsStore);
  const latest = lane.runs.at(-1);
  const managed = latest?.kind === "Managed" ? latest : null;
  if (!managed && !canStartIn(lane)) {
    return null;
  }

  const choice: ModelChoice = managed ? { agentId: managed.agentId, model: managed.model ?? null, effort: null } : initialChoice(catalog, settings);
  if (choice.agentId === "") {
    return null;
  }

  const agent = agentLabel(choice.agentId);
  return choice.model === null
    ? t("repositories.lane.git.resolver.defaultModel", { agent })
    : t("repositories.lane.git.resolver.model", { agent, model: modelName(choice, models) });
}
