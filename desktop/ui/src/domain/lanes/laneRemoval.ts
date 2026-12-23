import { agentsStore, radarStore } from "../../state/stores";
import { setLaneHidden } from "./hiddenLanes";

const laneRemovalTimeoutMs = 120_000;

function isLaneGone(repositoryId: string, laneId: string): boolean {
  const inRadar = radarStore.get()[repositoryId]?.lanes.some((lane) => lane.id === laneId) ?? false;
  const hasRuns = Object.values(agentsStore.get()).some((session) => session.repositoryId === repositoryId && session.laneId === laneId);
  return !inRadar && !hasRuns;
}

export function hideLaneUntilGone(repositoryId: string, laneId: string, timeoutMs: number = laneRemovalTimeoutMs): Promise<boolean> {
  setLaneHidden(repositoryId, laneId, true);
  return new Promise((resolve) => {
    let done = false;
    const subscriptions: (() => void)[] = [];
    const finish = (gone: boolean) => {
      if (done) {
        return;
      }

      done = true;
      subscriptions.forEach((unsubscribe) => unsubscribe());
      clearTimeout(timer);
      setLaneHidden(repositoryId, laneId, false);
      resolve(gone);
    };
    const check = () => {
      if (isLaneGone(repositoryId, laneId)) {
        finish(true);
      }
    };
    const timer = setTimeout(() => finish(false), timeoutMs);
    subscriptions.push(radarStore.subscribe(check), agentsStore.subscribe(check));
    check();
  });
}

export function showLaneAgain(repositoryId: string, laneId: string): void {
  setLaneHidden(repositoryId, laneId, false);
}
