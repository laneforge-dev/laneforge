import { toast } from "sonner";
import { ApiError } from "../../api/apiError";
import { folderName } from "../../lib/format";
import { navigate } from "../../router/useRoute";
import { registerRepository } from "../../state/actions";
import { runBusyTask } from "../../state/busyTask";
import { notGitErrorCode, openInitializeGit } from "../repositories/importSessions";
import { pickFolder } from "./pickFolder";

export async function addRepositoryFromPicker(): Promise<void> {
  let path: string | null;
  try {
    path = await pickFolder();
  } catch {
    toast.error("The folder picker is not available here.");
    return;
  }

  if (!path) {
    return;
  }

  try {
    const repository = await runBusyTask(
      { title: `Adding ${folderName(path)}…`, body: "Reading the repository and mapping its lanes." },
      () => registerRepository(path)
    );
    toast.success("Repository added");
    navigate({ name: "repositories", repositoryId: repository.id });
  } catch (error) {
    if (error instanceof ApiError && error.errorCode === notGitErrorCode) {
      openInitializeGit(path);
      return;
    }

    toast.error(error instanceof ApiError ? error.message : "The repository could not be added.");
  }
}
