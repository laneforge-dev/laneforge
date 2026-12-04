import { toast } from "sonner";
import type { Repository } from "../../api/types/repositories";
import { ConfirmDialog } from "../../components/ConfirmDialog";
import { removeRepository } from "../../state/actions";

interface RemoveRepositoryDialogProps {
  repository: Repository | null;
  onClose: () => void;
}

export function RemoveRepositoryDialog({ repository, onClose }: RemoveRepositoryDialogProps) {
  const confirm = async () => {
    if (!repository) {
      return;
    }

    onClose();
    try {
      await removeRepository(repository.id);
      toast.success(`${repository.name} removed`);
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "The repository could not be removed.");
    }
  };

  return (
    <ConfirmDialog
      open={repository !== null}
      title={`Remove ${repository?.name ?? "repository"}?`}
      body="Laneforge stops watching it and deletes the sessions it ran in this repository. Your files, branches and worktrees stay as they are."
      confirmLabel="Remove"
      onConfirm={() => void confirm()}
      onCancel={onClose}
    />
  );
}
