import { keepEqual, keepEqualItems } from "../../lib/keepEqual";
import { createDerivedStore } from "../../state/derivedStore";
import { agentsStore, radarStore, repositoriesStore } from "../../state/stores";
import { pendingInputsStore } from "../pendingInputs/pendingInputs";
import { laneKey } from "./cockpitLanes";
import { hiddenLanesStore } from "./hiddenLanes";
import { allRepositoryLanes, laneBySession, type LaneEntry, type RepositoryLanes } from "./laneModel";

export interface RepositoryLanesState {
  groups: RepositoryLanes[];
  byKey: ReadonlyMap<string, LaneEntry>;
  bySession: Map<string, LaneEntry>;
  pending: ReadonlySet<string>;
}

const pendingSessionsStore = createDerivedStore<ReadonlySet<string>>([pendingInputsStore], (previous) =>
  keepEqual(previous, new Set(pendingInputsStore.get().map((input) => input.sessionId)))
);

function keepGroup(previous: RepositoryLanes | undefined, next: RepositoryLanes): RepositoryLanes {
  const lanes = keepEqualItems(previous?.lanes, next.lanes, laneKey);
  const mainIndex = next.mainLane ? next.lanes.indexOf(next.mainLane) : -1;
  const mainLane = mainIndex >= 0 ? lanes[mainIndex] : keepEqual(previous?.mainLane, next.mainLane);
  return keepEqual(previous, { ...next, lanes, mainLane });
}

export const repositoryLanesStore = createDerivedStore<RepositoryLanesState>(
  [repositoriesStore, radarStore, agentsStore, pendingSessionsStore, hiddenLanesStore],
  (previous) => {
    const pending = pendingSessionsStore.get();
    const known = new Map(previous?.groups.map((group) => [group.repository.id, group]));
    const groups = keepEqual(
      previous?.groups,
      allRepositoryLanes(repositoriesStore.get(), radarStore.get(), Object.values(agentsStore.get()), pending, hiddenLanesStore.get())
        .map((group) => keepGroup(known.get(group.repository.id), group))
    );
    if (previous && previous.groups === groups && previous.pending === pending) {
      return previous;
    }

    return {
      groups,
      byKey: new Map(groups.flatMap((group) => group.lanes.map((lane) => [laneKey(lane), lane]))),
      bySession: laneBySession(groups),
      pending
    };
  }
);

export function shownLane(key: string): LaneEntry | undefined {
  const lane = repositoryLanesStore.get().byKey.get(key);
  return lane?.archived ? undefined : lane;
}
