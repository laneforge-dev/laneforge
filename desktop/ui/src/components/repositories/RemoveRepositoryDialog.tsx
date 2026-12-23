import { t } from "@/i18n";
import type { Repository } from "../../api/types/repositories";
import { ConfirmDialog } from "../ConfirmDialog";
import { useRetainedValue } from "../../lib/useRetainedValue";
import { removeRepositoryWithUndo } from "../../domain/repositories/removeRepository";

interface RemoveRepositoryDialogProps {
  repository: Repository | null;
  onClose: () => void;
}

export function RemoveRepositoryDialog({ repository: openRepository, onClose }: RemoveRepositoryDialogProps) {
  const repository = useRetainedValue(openRepository);
  const confirm = () => {
    if (!repository) {
      return;
    }

    onClose();
    removeRepositoryWithUndo(repository);
  };

  return (
    <ConfirmDialog
      open={openRepository !== null}
      title={repository ? t("removeRepository.title", { name: repository.name }) : t("removeRepository.titleFallback")}
      body={t("removeRepository.body")}
      confirmLabel={t("removeRepository.confirm")}
      tone="danger"
      onConfirm={confirm}
      onCancel={onClose}
    />
  );
}
