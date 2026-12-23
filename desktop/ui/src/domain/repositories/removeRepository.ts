import { toast } from "sonner";
import { formatProblem, t } from "@/i18n";
import { ApiError } from "../../api/apiError";
import type { Repository } from "../../api/types/repositories";
import { parseRoute } from "../../router/route";
import { navigate } from "../../router/useRoute";
import { removeRepository } from "../../state/actions";
import { repositoriesStore } from "../../state/stores";

export const removeUndoWindowMs = 10_000;

function leaveRemovedRepository(repositoryId: string): void {
  const route = parseRoute(window.location.hash);
  if ((route.name === "lane" || route.name === "revision" || route.name === "repositories") && route.repositoryId === repositoryId) {
    navigate({ name: "repositories", repositoryId: null });
  }
}

function restore(repository: Repository, index: number): void {
  repositoriesStore.set((current) => {
    if (current.some((candidate) => candidate.id === repository.id)) {
      return current;
    }

    const next = [...current];
    next.splice(Math.min(index, next.length), 0, repository);
    return next;
  });
}

export function removeRepositoryWithUndo(repository: Repository): void {
  const index = repositoriesStore.get().findIndex((candidate) => candidate.id === repository.id);
  repositoriesStore.set((current) => current.filter((candidate) => candidate.id !== repository.id));
  leaveRemovedRepository(repository.id);

  const remove = async () => {
    try {
      await removeRepository(repository.id);
    } catch (error) {
      restore(repository, index);
      toast.error(error instanceof ApiError ? formatProblem(error) : t("removeRepository.failed"));
    }
  };

  const timer = window.setTimeout(() => void remove(), removeUndoWindowMs);
  toast.success(t("removeRepository.done", { name: repository.name }), {
    id: `repository-removed-${repository.id}`,
    duration: removeUndoWindowMs,
    action: {
      label: t("removeRepository.undo"),
      onClick: () => {
        window.clearTimeout(timer);
        restore(repository, index);
      }
    }
  });
}
