import { useEffect, useMemo, useState } from "react";
import { ApiError } from "../../../api/apiError";
import type { LaneGitFile } from "../../../api/types/laneGit";
import type { ChangedFile, DiffFileContent } from "../../../api/types/radar";
import { EmptyState } from "../../../components/EmptyState";
import { requireClient } from "../../../state/stores";
import { DiffEditorPane } from "../../diff/DiffEditorPane";
import { DiffFileList } from "../../diff/DiffFileList";

interface CommitFilePickerProps {
  repositoryId: string;
  laneId: string;
  files: LaneGitFile[];
  checked: Set<string>;
  disabled: boolean;
  onCheck: (paths: string[], checked: boolean) => void;
}

const noOverlaps = new Set<string>();

export function CommitFilePicker({ repositoryId, laneId, files, checked, disabled, onCheck }: CommitFilePickerProps) {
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
          current && setError({ path: focused, message: reason instanceof ApiError ? reason.message : "The file could not be loaded." })
      );
    return () => {
      current = false;
    };
  }, [repositoryId, laneId, focused]);

  const file = loaded?.path === focused ? loaded.file : null;
  const failure = error?.path === focused ? error.message : null;

  return (
    <div className="grid min-h-0 grid-cols-[minmax(240px,320px)_minmax(0,1fr)] gap-4">
      <div className="flex min-h-0 flex-col">
        <DiffFileList
          files={changed}
          selected={focused}
          overlapping={noOverlaps}
          onSelect={setFocused}
          checks={{ checked, onCheck, disabled, label: (path) => `Commit ${path}` }}
        />
      </div>
      <div className="min-h-0 overflow-hidden">
        {failure ? <EmptyState title="Diff unavailable" body={failure} /> : <DiffEditorPane file={file} selected={focused} className="min-h-[240px]" />}
      </div>
    </div>
  );
}
