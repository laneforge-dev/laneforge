import { useState } from "react";
import { Archive, ArchiveRestore, Trash2 } from "lucide-react";
import { t } from "@/i18n";
import { Callout } from "../../components/Callout";
import { DeleteLaneDialog, type DeletableLane } from "./lanes/DeleteLaneDialog";
import { IconAction } from "../../components/IconAction";
import { archiveBlockReason, canArchiveLane, setLaneArchived } from "../../domain/lanes/laneArchive";
import type { LaneLifecycle } from "../../domain/lanes/laneLifecycle";
import type { LaneEntry } from "../../domain/lanes/laneModel";

export function LaneLifecycleNote({ lane, lifecycle, baseBranch }: { lane: LaneEntry; lifecycle: Exclude<LaneLifecycle, "active">; baseBranch: string }) {
  const [removing, setRemoving] = useState<DeletableLane | null>(null);
  const archiveReason = archiveBlockReason(lane);
  const archiveLabel = t("repositories.tree.archiveLane");
  const archiveDisabled = !canArchiveLane(lane);

  return (
    <Callout
      role="status"
      data-lane-lifecycle={lifecycle}
      data-toast-clearance=""
      className="mx-[clamp(16px,2.5vw,32px)] mb-4 flex-none"
      title={t(lifecycle === "merged" ? "repositories.lane.lifecycle.merged" : "repositories.lane.lifecycle.archived", { base: baseBranch })}
      action={
        lifecycle === "archived" ? (
          <IconAction label={t("repositories.tree.unarchiveLane")} size="icon-sm" onClick={() => void setLaneArchived(lane, false)}>
            <ArchiveRestore aria-hidden="true" />
          </IconAction>
        ) : (
          <>
            <IconAction label={t("radar.lanes.menu.delete")} size="icon-sm" onClick={() => setRemoving({ repositoryId: lane.repositoryId, id: lane.id, label: lane.name })}>
              <Trash2 aria-hidden="true" />
            </IconAction>
            <IconAction label={archiveLabel} reason={archiveReason} size="icon-sm" disabled={archiveDisabled} onClick={() => void setLaneArchived(lane, true)}>
              <Archive aria-hidden="true" />
            </IconAction>
          </>
        )
      }
    >
      {t(lifecycle === "merged" ? "repositories.lane.lifecycle.mergedHint" : "repositories.lane.lifecycle.archivedHint")}
      <DeleteLaneDialog lane={removing} onClose={() => setRemoving(null)} />
    </Callout>
  );
}
