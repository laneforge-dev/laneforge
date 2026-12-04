import { toast } from "sonner";
import { ApiError } from "../../api/apiError";
import { registerRepository } from "../../state/actions";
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
    await registerRepository(path);
    toast.success("Repository added");
  } catch (error) {
    toast.error(error instanceof ApiError ? error.message : "The repository could not be added.");
  }
}
