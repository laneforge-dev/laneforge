import { useMemo } from "react";
import { useStore } from "../../state/createStore";
import { pendingInputsStore } from "../../state/pendingInputs";
import { agentsStore, radarStore, repositoriesStore } from "../../state/stores";
import { useRepositoryLanes } from "../repositories/useRepositoryLanes";
import { unreadResponses } from "./unreadResponses";
import { workspaceConflicts } from "./workspaceConflicts";

export function useAttentionCount(): number {
  const inputs = useStore(pendingInputsStore);
  const agents = useStore(agentsStore);
  const radar = useStore(radarStore);
  const repositories = useStore(repositoriesStore);
  const { bySession } = useRepositoryLanes();
  return useMemo(
    () =>
      inputs.filter((input) => bySession.has(input.sessionId)).length
      + unreadResponses(agents).filter((session) => bySession.has(session.id)).length
      + workspaceConflicts(radar, repositories).length,
    [inputs, agents, radar, repositories, bySession]
  );
}
