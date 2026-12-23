import { registerRadarChanged } from "../../../state/serverEvents";
import { snapshotWithoutArchivedLanes } from "../../../domain/radar/archivedLanes";
import { agentsStore, repositoriesStore } from "../../../state/stores";
import { newOverlaps } from "./overlapChanges";
import { notifyOverlaps } from "./overlapNotifier";

export function registerRadarEvents(): void {
  registerRadarChanged((previous, snapshot) => {
    const added = newOverlaps(previous, snapshot);
    const repository = repositoriesStore.get().find((candidate) => candidate.id === snapshot.repositoryId);
    if (repository && added.length > 0) {
      const { overlaps } = snapshotWithoutArchivedLanes(repository, { ...snapshot, overlaps: added }, Object.values(agentsStore.get()));
      void notifyOverlaps(repository.name, overlaps);
    }
  });
}
