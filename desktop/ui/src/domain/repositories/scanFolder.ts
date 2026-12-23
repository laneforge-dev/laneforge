import { formatProblem, t } from "@/i18n";
import { toast } from "sonner";
import { ApiError } from "../../api/apiError";
import type { DiscoveredRepository, Repository } from "../../api/types/repositories";
import { navigate } from "../../router/useRoute";
import { registerRepository } from "../../state/actions";
import { runBusyTask } from "../../state/busyTask";
import { uiStore } from "../../state/stores";
import { pickFolder } from "../../lib/pickFolder";

interface ScanAddFailure {
  repository: DiscoveredRepository;
  message: string;
}

interface ScanAddResult {
  added: Repository[];
  failures: ScanAddFailure[];
}

export function openScanFolder(path: string): void {
  uiStore.set((current) => ({ ...current, scanFolder: { path }, commandMenuOpen: false }));
}

export function closeScanFolder(): void {
  uiStore.set((current) => ({ ...current, scanFolder: null }));
}

export async function pickScanFolder(): Promise<string | null> {
  try {
    return await pickFolder({ title: t("repositories.scan.pickerTitle"), prompt: t("repositories.scan.pickerPrompt") });
  } catch {
    toast.error(t("repositories.add.pickerUnavailable"));
    return null;
  }
}

export async function scanFolderFromPicker(): Promise<void> {
  const path = await pickScanFolder();
  if (path) {
    openScanFolder(path);
  }
}

export async function addDiscoveredRepositories(repositories: DiscoveredRepository[]): Promise<ScanAddResult> {
  const added: Repository[] = [];
  const failures: ScanAddFailure[] = [];
  await runBusyTask(
    { title: t("repositories.scan.busyTitle", { count: repositories.length }), body: t("repositories.scan.busyBody") },
    async () => {
      for (const repository of repositories) {
        try {
          added.push(await registerRepository(repository.path));
        } catch (error) {
          failures.push({ repository, message: error instanceof ApiError ? formatProblem(error) : t("repositories.add.failed") });
        }
      }
    }
  );

  if (failures.length > 0) {
    toast.error(t("repositories.scan.addedSome", { added: added.length, count: repositories.length }), {
      description: failures.map((failure) => t("repositories.scan.failure", { name: failure.repository.name, message: failure.message })).join("\n")
    });
  }

  if (added.length > 0) {
    closeScanFolder();
    navigate({ name: "repositories", repositoryId: added.length === 1 ? added[0].id : null });
  }

  return { added, failures };
}
