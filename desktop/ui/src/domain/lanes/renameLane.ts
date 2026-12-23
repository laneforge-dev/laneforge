import { formatProblem, t } from "@/i18n";
import { ApiError } from "../../api/apiError";
import { createStore } from "../../state/createStore";
import { renameLane } from "../../state/actions";
import { isValidLaneName, normalizeLaneName } from "./laneName";

export interface RenameLaneRequest {
  repositoryId: string;
  laneId: string;
  name: string;
  branch: string | null;
}

type RenameLaneResult = { kind: "renamed"; name: string } | { kind: "unchanged" } | { kind: "invalid"; message: string } | { kind: "failed"; message: string };

export const renameLaneStore = createStore<RenameLaneRequest | null>(null);

export function openRenameLane(request: RenameLaneRequest): void {
  renameLaneStore.set(request);
}

export function closeRenameLane(): void {
  renameLaneStore.set(null);
}

function laneNameProblem(name: string): string | null {
  if (normalizeLaneName(name) === "") {
    return t("repositories.newLane.enterName");
  }

  return isValidLaneName(name) ? null : t("repositories.newLane.invalidName");
}

export async function submitLaneName(repositoryId: string, laneId: string, previous: string, next: string): Promise<RenameLaneResult> {
  const name = normalizeLaneName(next);
  const problem = laneNameProblem(name);
  if (problem) {
    return { kind: "invalid", message: problem };
  }

  if (name === previous) {
    return { kind: "unchanged" };
  }

  try {
    const lane = await renameLane(repositoryId, laneId, name);
    return { kind: "renamed", name: lane.name };
  } catch (error) {
    if (error instanceof ApiError) {
      const field = error.errorCode === "Validation.Failed" ? error.fieldError("name") : null;
      return field ? { kind: "invalid", message: field } : { kind: "failed", message: formatProblem(error) };
    }

    return { kind: "failed", message: t("repositories.rename.failed") };
  }
}
