import type { ReactNode } from "react";
import { AgentView } from "../features/agent/AgentView";
import { DiffEditorPane } from "../features/diff/DiffEditorPane";
import { DiffFileList } from "../features/diff/DiffFileList";
import { DiffView } from "../features/diff/DiffView";
import { RevisionDiffView } from "../features/diff/RevisionDiffView";
import { RepositoryTasksTab } from "../features/tasks/RepositoryTasksTab";
import { LanePanesProvider, type LanePanes } from "../features/repositories/lanePanes";
import { LaneGitActionHost } from "../features/repositories/git/LaneGitActionHost";
import { LaneGitHostContext } from "../features/repositories/lanes/laneGitHost";

const lanePanes: LanePanes = {
  Agent: AgentView,
  Diff: DiffView,
  RevisionDiff: RevisionDiffView,
  Tasks: RepositoryTasksTab,
  DiffEditor: DiffEditorPane,
  DiffFileList
};

export function AppLanePanes({ children }: { children: ReactNode }) {
  return (
    <LanePanesProvider value={lanePanes}>
      <LaneGitHostContext.Provider value={LaneGitActionHost}>{children}</LaneGitHostContext.Provider>
    </LanePanesProvider>
  );
}
