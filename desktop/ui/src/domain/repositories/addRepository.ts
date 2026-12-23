import { formatProblem, t } from "@/i18n";
import { repositoriesStore } from "../../state/stores";
import { toast } from "sonner";
import { ApiError } from "../../api/apiError";
import { folderName } from "../../lib/format";
import { navigate } from "../../router/useRoute";
import { registerRepository } from "../../state/actions";
import { runBusyTask } from "../../state/busyTask";
import { notGitErrorCode, openInitializeGit } from "./importSessions";
import { pickFolder } from "../../lib/pickFolder";
import { isAbsolutePath } from "../../lib/paths";

const errorToastId = "add-repository-error";
const pathNotAbsoluteCode = "Validation.PathNotAbsolute";

function failureText(error: unknown): string {
  if (!(error instanceof ApiError)) {
    return t("repositories.add.failed");
  }

  return error.fields.some((field) => field.code === pathNotAbsoluteCode) ? t("repositories.add.notAbsolute") : formatProblem(error);
}

export async function addRepositoryFromPicker(): Promise<void> {
  let path: string | null;
  try {
    path = await pickFolder();
  } catch {
    toast.error(t("repositories.add.pickerUnavailable"));
    return;
  }

  if (!path) {
    return;
  }

  if (!isAbsolutePath(path)) {
    toast.error(t("repositories.add.notAbsolute"), { id: errorToastId });
    return;
  }

  toast.dismiss(errorToastId);
  const known = new Set(repositoriesStore.get().map((repository) => repository.id));
  try {
    const repository = await runBusyTask(
      { title: t("repositories.add.busyTitle", { name: folderName(path) }), body: t("repositories.add.busyBody") },
      () => registerRepository(path)
    );
    if (known.has(repository.id)) {
      toast.info(t("repositories.add.alreadyAdded", { name: repository.name }));
    }
    navigate({ name: "repositories", repositoryId: repository.id });
  } catch (error) {
    if (error instanceof ApiError && error.errorCode === notGitErrorCode) {
      openInitializeGit(path);
      return;
    }

    toast.error(failureText(error), { id: errorToastId });
  }
}
