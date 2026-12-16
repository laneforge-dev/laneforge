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

export function importSummary(result: ImportSessionsResponse): string {
  const imported = result.imported.length;
  const skipped = result.skipped.length;
  const done = imported === 1 ? "Imported 1 session" : `Imported ${imported} sessions`;
  if (skipped === 0) {
    return done;
  }

  const notRegistered = result.skipped.filter((skip) => skip.reason === "NotRegistered").length;
  const reason = notRegistered === skipped ? "their folders are not in a registered repository" : "they could not be found";
  return `${done}. ${skipped === 1 ? "1 session was" : `${skipped} sessions were`} skipped because ${reason}.`;
}

export async function importAndReport(keys: SessionImportKey[]): Promise<ImportSessionsResponse | null> {
  if (keys.length === 0) {
    return null;
  }

  try {
    const result = await runBusyTask(
      { title: keys.length === 1 ? "Importing a session…" : `Importing ${keys.length} sessions…`, body: "Reading the transcripts and attaching them to their lanes." },
      () => importSessions(keys)
    );
    if (result.imported.length === 0) {
      toast.error(importSummary(result));
    } else {
      toast.success(importSummary(result));
    }

    return result;
  } catch (error) {
    toast.error(error instanceof ApiError ? error.message : "The sessions could not be imported.");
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
      { title: `Adding ${folderName(path)}…`, body: "Reading the repository and mapping its lanes." },
      () => registerRepository(path)
    );
  } catch (error) {
    if (error instanceof ApiError && error.errorCode === notGitErrorCode) {
      openInitializeGit(path, keys);
      return;
    }

    toast.error(error instanceof ApiError ? error.message : "The repository could not be added.");
    return;
  }

  toast.success("Repository added");
  closeImportSessions();
  openResult(await importAndReport(keys), repository);
}

export async function initializeGitAndImport(path: string, keys: SessionImportKey[]): Promise<void> {
  let repository: Repository;
  try {
    repository = await runBusyTask(
      { title: `Initializing Git in ${folderName(path)}…`, body: "Creating the repository, committing the folder and adding it to Laneforge." },
      () => initializeRepository(path)
    );
  } catch (error) {
    toast.error(error instanceof ApiError ? error.message : "Git could not be initialized.");
    return;
  }

  closeInitializeGit();
  toast.success(`Initialized Git in ${repository.name}`);
  openResult(await importAndReport(keys), repository);
}
