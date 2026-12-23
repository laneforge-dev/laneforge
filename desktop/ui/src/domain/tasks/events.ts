import { registerRadarChanged, registerSnapshotRefresh } from "../../state/serverEvents";
import { repositoriesStore } from "../../state/stores";
import { pendingInputsChangeTime, pendingInputsStore } from "../pendingInputs/pendingInputs";
import { forgetRepositoryTasks, issueRepositoriesStore, linksAnyLane, reloadLoadedTasks, tasksLoadedSince } from "./taskStore";

const needsYouRefreshDelayMs = 300;

export function registerTaskEvents(): void {
  registerSnapshotRefresh(reloadLoadedTasks);
  registerRadarChanged((previous, snapshot) => {
    if (!previous) {
      return;
    }

    const current = new Set(snapshot.lanes.map((lane) => lane.id));
    const gone = new Set(previous.lanes.map((lane) => lane.id).filter((laneId) => !current.has(laneId)));
    if (linksAnyLane(gone)) {
      void reloadLoadedTasks().catch(() => undefined);
    }
  });
  forgetTasksOfRemovedRepositories();
  refreshNeedsYouOnPendingInputs();
}

function forgetTasksOfRemovedRepositories(): void {
  let known = new Set(repositoriesStore.get().map((repository) => repository.id));
  repositoriesStore.subscribe(() => {
    const current = new Set(repositoriesStore.get().map((repository) => repository.id));
    for (const repositoryId of known) {
      if (!current.has(repositoryId)) {
        forgetRepositoryTasks(repositoryId);
      }
    }
    if (current.size !== known.size || [...current].some((repositoryId) => !known.has(repositoryId))) {
      issueRepositoriesStore.set(null);
    }
    known = current;
  });
}

function refreshNeedsYouOnPendingInputs(): void {
  let previous = pendingInputsStore.get();
  let timer: ReturnType<typeof setTimeout> | undefined;
  let changedAt = Number.NEGATIVE_INFINITY;
  pendingInputsStore.subscribe(() => {
    const current = pendingInputsStore.get();
    if (current === previous) {
      return;
    }
    previous = current;
    const changeTime = pendingInputsChangeTime();
    changedAt = timer === undefined ? changeTime : Math.max(changedAt, changeTime);
    clearTimeout(timer);
    timer = setTimeout(() => {
      timer = undefined;
      if (!tasksLoadedSince(changedAt)) {
        void reloadLoadedTasks().catch(() => undefined);
      }
    }, needsYouRefreshDelayMs);
  });
}
