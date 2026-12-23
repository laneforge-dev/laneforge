import type { RadarUpdated, RepositoryAdded, RepositoryRemoved } from "../../../api/types/radar";
import { ServerEventTypes } from "../../../api/types/serverEvents";
import { runIsolated } from "../../../lib/runIsolated";
import { addRepositoryFromServer, forgetRepository, refreshRepositories, storeRadarUpdate } from "../../../state/actions";
import { runRadarChanged } from "../../../state/serverEvents";
import { radarStore, repositoriesStore } from "../../../state/stores";
import { payloadHandler } from "../serverEventHandler";

let refreshingUnknownRepository = false;

export const radarUpdatedHandler = payloadHandler<RadarUpdated>(ServerEventTypes.radarUpdated, ({ snapshot }) => {
  if (!repositoriesStore.get().some((repository) => repository.id === snapshot.repositoryId)) {
    refreshUnknownRepository();
  }

  const previous = radarStore.get()[snapshot.repositoryId];
  storeRadarUpdate(snapshot);
  runRadarChanged(previous, snapshot);
});

export const repositoryAddedHandler = payloadHandler<RepositoryAdded>(ServerEventTypes.repositoryAdded, (added) =>
  addRepositoryFromServer(added.repository)
);

export const repositoryRemovedHandler = payloadHandler<RepositoryRemoved>(ServerEventTypes.repositoryRemoved, (removed) =>
  forgetRepository(removed.repositoryId)
);

function refreshUnknownRepository(): void {
  if (refreshingUnknownRepository) {
    return;
  }

  refreshingUnknownRepository = true;
  runIsolated("Unknown repository refresh", () =>
    refreshRepositories().finally(() => {
      refreshingUnknownRepository = false;
    })
  );
}
