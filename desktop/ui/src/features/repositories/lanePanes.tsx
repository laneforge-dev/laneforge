import { createContext, useContext, type ComponentType, type ReactNode } from "react";
import type { AgentSession } from "../../api/types/agents";
import type { ChangedFile, DiffFileContent, RevisionKind } from "../../api/types/radar";
import type { OverlappingFiles } from "../../domain/radar/overlappingFiles";

interface AgentPaneProps {
  id: string;
  focusRunId?: string | null;
  focusSequence?: number | null;
  earlierRuns?: AgentSession[];
  readOnly?: boolean;
  readOnlyNote?: ReactNode;
  embedded?: boolean;
  toolbarSlot?: HTMLElement | null;
  onSessionTitle?: (title: string | null) => void;
}

interface DiffPaneProps {
  repositoryId: string;
  laneId: string;
  path: string | null;
  onDiscard?: (path: string) => void;
}

interface RevisionDiffPaneProps {
  repositoryId: string;
  laneId: string;
  kind: RevisionKind;
  sha: string;
  path: string | null;
}

interface TasksPaneProps {
  repositoryId: string;
}

export interface DiffEditorPaneProps {
  file: DiffFileContent | null;
  selected: string | null;
  className?: string;
}

interface DiffFileChecks {
  checked: Set<string>;
  onCheck: (paths: string[], checked: boolean) => void;
  label: (path: string) => string;
  disabled?: boolean;
}

interface DiffFileListPaneProps {
  files: ChangedFile[];
  selected: string | null;
  overlapping: OverlappingFiles;
  onSelect: (path: string) => void;
  onDiscard?: (path: string) => void;
  checks?: DiffFileChecks;
}

export interface LanePanes {
  Agent: ComponentType<AgentPaneProps>;
  Diff: ComponentType<DiffPaneProps>;
  RevisionDiff: ComponentType<RevisionDiffPaneProps>;
  Tasks: ComponentType<TasksPaneProps>;
  DiffEditor: ComponentType<DiffEditorPaneProps>;
  DiffFileList: ComponentType<DiffFileListPaneProps>;
}

const LanePanesContext = createContext<LanePanes | null>(null);

export const LanePanesProvider = LanePanesContext.Provider;

export function useLanePanes(): LanePanes {
  const panes = useContext(LanePanesContext);
  if (!panes) {
    throw new Error("LanePanesProvider is missing.");
  }

  return panes;
}
