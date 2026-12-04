import { useState } from "react";
import { toast } from "sonner";
import { ApiError } from "../../api/apiError";
import { ConfirmDialog } from "../../components/ConfirmDialog";
import { removeLane } from "../../state/actions";

export interface RemovableLane {
  repositoryId: string;
  id: string;
  label: string;
  branch: string;
}

interface RemoveLaneDialogProps {
  lane: RemovableLane | null;
  onClose: () => void;
}

export function RemoveLaneDialog({ lane, onClose }: RemoveLaneDialogProps) {
  const [deleteFromDisk, setDeleteFromDisk] = useState(true);

  const confirm = async () => {
    if (!lane) {
      return;
    }

    onClose();
    try {
      await removeLane(lane.repositoryId, lane.id, deleteFromDisk);
      toast.success(`${lane.label} removed`);
    } catch (error) {
      toast.error(error instanceof ApiError ? error.message : "The lane could not be removed.");
    }
  };

  return (
    <ConfirmDialog
      open={lane !== null}
      title={`Remove ${lane?.label ?? "lane"}?`}
      body="Its agent sessions are stopped and deleted from Laneforge."
      confirmLabel="Remove lane"
      tone="danger"
      detail={
        <label className="flex items-start gap-2">
          <input
            type="checkbox"
            checked={deleteFromDisk}
            onChange={(event) => setDeleteFromDisk(event.target.checked)}
            className="mt-1 accent-[var(--accent)]"
          />
          <span>
            Also delete the worktree and branch <code>{lane?.branch}</code> from disk
            <small className="block text-muted-foreground">Uncommitted changes are lost. Without this the lane stays in Radar.</small>
          </span>
        </label>
      }
      onConfirm={() => void confirm()}
      onCancel={onClose}
    />
  );
}
