import { useMemo } from "react";
import { useStore } from "../../state/createStore";
import { pendingInputsStore } from "../../state/pendingInputs";
import { agentsStore, radarStore, repositoriesStore } from "../../state/stores";
import { allRepositoryLanes, laneBySession, type LaneEntry, type RepositoryLanes } from "./laneModel";

export interface RepositoryLanesState {
  groups: RepositoryLanes[];
  bySession: Map<string, LaneEntry>;
  pending: ReadonlySet<string>;
}

export function useRepositoryLanes(): RepositoryLanesState {
  const repositories = useStore(repositoriesStore);
  const radar = useStore(radarStore);
  const agents = useStore(agentsStore);
  const inputs = useStore(pendingInputsStore);
  const pending = useMemo(() => new Set(inputs.map((input) => input.sessionId)), [inputs]);
  const groups = useMemo(
    () => allRepositoryLanes(repositories, radar, Object.values(agents), pending),
    [repositories, radar, agents, pending]
  );
  const bySession = useMemo(() => laneBySession(groups), [groups]);
  return { groups, bySession, pending };
}
