import { formatProblem, t } from "@/i18n";
import { toast } from "sonner";
import { ApiError } from "../../api/apiError";
import type { Repository } from "../../api/types/repositories";
import type { ImportSessionsResponse, SessionImportCandidate, SessionImportKey } from "../../api/types/sessionImports";
import { folderName } from "../../lib/format";
import { navigate } from "../../router/useRoute";
import { importSessions, initializeRepository, registerRepository } from "../../state/actions";
import { runBusyTask } from "../../state/busyTask";
import { uiStore } from "../../state/stores";

export const notGitErrorCode = "Repository.NotGitRepository";

export function sessionKey(candidate: SessionImportKey | SessionImportCandidate): string {
  return `${candidate.agentId}:${candidate.externalSessionId}`;
}

export function openImportSessions(repositoryId: string | null = null): void {
  uiStore.set((current) => ({ ...current, importSessions: { repositoryId }, commandMenuOpen: false }));
}

export function closeImportSessions(): void {
  uiStore.set((current) => ({ ...current, importSessions: null }));
}

export function openInitializeGit(path: string, importKeys: SessionImportKey[] = []): void {
  uiStore.set((current) => ({ ...current, initializeGit: { path, importKeys }, importSessions: null }));
}

export function closeInitializeGit(): void {
  uiStore.set((current) => ({ ...current, initializeGit: null }));
}

function importSummary(result: ImportSessionsResponse): string {
  const imported = result.imported.length;
  const skipped = result.skipped.length;
  const done = t("repositories.import.imported", { count: imported });
  if (skipped === 0) {
    return done;
  }

  const notRegistered = result.skipped.filter((skip) => skip.reason === "NotRegistered").length;
  return t(notRegistered === skipped ? "repositories.import.skippedNotRegistered" : "repositories.import.skippedMissing", { done, count: skipped });
}

export async function importAndReport(keys: SessionImportKey[]): Promise<ImportSessionsResponse | null> {
  if (keys.length === 0) {
    return null;
  }

  try {
    const result = await runBusyTask(
      { title: t("repositories.import.busyTitle", { count: keys.length }), body: t("repositories.import.busyBody") },
      () => importSessions(keys)
    );
    if (result.imported.length === 0) {
      toast.error(importSummary(result));
    } else {
      toast.success(importSummary(result));
    }

    return result;
  } catch (error) {
    toast.error(error instanceof ApiError ? formatProblem(error) : t("repositories.import.failed"));
    return null;
  }
}

function openResult(result: ImportSessionsResponse | null, repository: Repository | null): void {
  const first = result?.imported[0];
  if (first) {
    navigate({ name: "session", id: first.id });
  } else if (repository) {
    navigate({ name: "repositories", repositoryId: repository.id });
  }
}

export async function addRepositoryAndImport(path: string, keys: SessionImportKey[]): Promise<void> {
  let repository: Repository;
  try {
    repository = await runBusyTask(
      { title: t("repositories.add.busyTitle", { name: folderName(path) }), body: t("repositories.add.busyBody") },
      () => registerRepository(path)
    );
  } catch (error) {
    if (error instanceof ApiError && error.errorCode === notGitErrorCode) {
      openInitializeGit(path, keys);
      return;
    }

    toast.error(error instanceof ApiError ? formatProblem(error) : t("repositories.add.failed"));
    return;
  }

  closeImportSessions();
  openResult(await importAndReport(keys), repository);
}

export async function initializeGitAndImport(path: string, keys: SessionImportKey[]): Promise<void> {
  let repository: Repository;
  try {
    repository = await runBusyTask(
      { title: t("repositories.initializeGit.busyTitle", { name: folderName(path) }), body: t("repositories.initializeGit.busyBody") },
      () => initializeRepository(path)
    );
  } catch (error) {
    toast.error(error instanceof ApiError ? formatProblem(error) : t("repositories.initializeGit.failed"));
    return;
  }

  closeInitializeGit();
  openResult(await importAndReport(keys), repository);
}
