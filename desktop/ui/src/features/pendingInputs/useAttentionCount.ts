import { useMemo } from "react";
import { useStore } from "../../state/createStore";
import { pendingInputsStore } from "../../state/pendingInputs";
import { agentsStore, radarStore, repositoriesStore } from "../../state/stores";
import { unreadResponses } from "./unreadResponses";
import { workspaceConflicts } from "./workspaceConflicts";

export function useAttentionCount(): number {
  const inputs = useStore(pendingInputsStore);
  const agents = useStore(agentsStore);
  const radar = useStore(radarStore);
  const repositories = useStore(repositoriesStore);
  return useMemo(
    () => inputs.length + unreadResponses(agents).length + workspaceConflicts(radar, repositories).length,
    [inputs, agents, radar, repositories]
  );
}
