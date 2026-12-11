import { toast } from "sonner";
import { ApiError } from "../../api/apiError";
import type { DiscoveredRepository, Repository } from "../../api/types/repositories";
import { navigate } from "../../router/useRoute";
import { registerRepository } from "../../state/actions";
import { runBusyTask } from "../../state/busyTask";
import { uiStore } from "../../state/stores";
import { pickFolder } from "../settings/pickFolder";

export interface ScanAddFailure {
  repository: DiscoveredRepository;
  message: string;
}

export interface ScanAddResult {
  added: Repository[];
  failures: ScanAddFailure[];
}

function plural(count: number): string {
  return `${count} ${count === 1 ? "repository" : "repositories"}`;
}

export function openScanFolder(path: string): void {
  uiStore.set((current) => ({ ...current, scanFolder: { path }, commandMenuOpen: false }));
}

export function closeScanFolder(): void {
  uiStore.set((current) => ({ ...current, scanFolder: null }));
}

export async function pickScanFolder(): Promise<string | null> {
  try {
    return await pickFolder({ title: "Scan a Folder for Repositories", prompt: "Absolute path of the folder to scan" });
  } catch {
    toast.error("The folder picker is not available here.");
    return null;
  }
}

export async function scanFolderFromPicker(): Promise<void> {
  const path = await pickScanFolder();
  if (path) {
    openScanFolder(path);
  }
}

export function addRepositoriesLabel(count: number): string {
  return count === 0 ? "Add repositories" : `Add ${plural(count)}`;
}

export async function addDiscoveredRepositories(repositories: DiscoveredRepository[]): Promise<ScanAddResult> {
  const added: Repository[] = [];
  const failures: ScanAddFailure[] = [];
  await runBusyTask(
    { title: `Adding ${plural(repositories.length)}…`, body: "Reading each repository and mapping its lanes." },
    async () => {
      for (const repository of repositories) {
        try {
          added.push(await registerRepository(repository.path));
        } catch (error) {
          failures.push({ repository, message: error instanceof ApiError ? error.message : "The repository could not be added." });
        }
      }
    }
  );

  if (failures.length === 0) {
    toast.success(`Added ${plural(added.length)}`);
  } else {
    toast.error(`Added ${added.length} of ${plural(repositories.length)}`, {
      description: failures.map((failure) => `${failure.repository.name}: ${failure.message}`).join("\n")
    });
  }

  if (added.length > 0) {
    closeScanFolder();
    navigate({ name: "repositories", repositoryId: added.length === 1 ? added[0].id : null });
  }

  return { added, failures };
}
