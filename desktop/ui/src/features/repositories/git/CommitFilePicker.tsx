import { useEffect, useMemo, useState } from "react";
import { useLanePanes } from "../lanePanes";
import { ApiError } from "../../../api/apiError";
import type { LaneGitFile } from "../../../api/types/laneGit";
import type { ChangedFile, DiffFileContent } from "../../../api/types/radar";
import { EmptyState } from "../../../components/EmptyState";
import { requireClient } from "../../../state/stores";
import type { OverlappingFiles } from "../../../domain/radar/overlappingFiles";
import { formatProblem, t } from "@/i18n";

interface CommitFilePickerProps {
  repositoryId: string;
  laneId: string;
  files: LaneGitFile[];
  checked: Set<string>;
  disabled: boolean;
  onCheck: (paths: string[], checked: boolean) => void;
}

const noOverlaps: OverlappingFiles = new Map();

export function CommitFilePicker({ repositoryId, laneId, files, checked, disabled, onCheck }: CommitFilePickerProps) {
  const { DiffEditor, DiffFileList } = useLanePanes();
  const changed = useMemo<ChangedFile[]>(
    () => files.map((file) => ({ path: file.path, changeKind: file.changeKind, committed: false, uncommitted: true })),
    [files]
  );
  const [focused, setFocused] = useState<string | null>(() => files[0]?.path ?? null);
  const [loaded, setLoaded] = useState<{ path: string; file: DiffFileContent } | null>(null);
  const [error, setError] = useState<{ path: string; message: string } | null>(null);

  useEffect(() => {
    if (!focused) {
      return;
    }

    let current = true;
    requireClient()
      .getLaneFile(repositoryId, laneId, focused, { uncommittedOnly: true })
      .then((file) => current && setLoaded({ path: focused, file }))
      .catch(
        (reason: unknown) =>
          current && setError({ path: focused, message: reason instanceof ApiError ? formatProblem(reason) : t("diff.fileLoadFailed") })
      );
    return () => {
      current = false;
    };
  }, [repositoryId, laneId, focused]);

  const file = loaded?.path === focused ? loaded.file : null;
  const failure = error?.path === focused ? error.message : null;

  return (
    <div className="grid min-h-0 grid-cols-[minmax(240px,320px)_minmax(0,1fr)] gap-4">
      <div data-commit-files="" className="flex min-h-0 flex-col">
        <DiffFileList
          files={changed}
          selected={focused}
          overlapping={noOverlaps}
          onSelect={setFocused}
          checks={{ checked, onCheck, disabled, label: (path) => t("repositories.git.commitFile", { path }) }}
        />
      </div>
      <div className="min-h-0 overflow-hidden">
        {failure ? <EmptyState title={t("repositories.git.diffUnavailable")} body={failure} /> : <DiffEditor file={file} selected={focused} className="min-h-[240px]" />}
      </div>
    </div>
  );
}
