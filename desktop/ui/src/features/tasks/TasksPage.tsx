import { useState } from "react";
import type { TaskContract } from "../../api/types/tasks";
import type { RemovedTasksKind } from "../../router/route";
import { canGoBack, goBack } from "../../router/navigationService";
import { StartLaneDialog } from "./StartLaneDialog";
import { TaskDetail } from "./TaskDetail";
import { TasksWorkspace } from "./TasksWorkspace";
import { openRemovedTasks, openTasks, useRemovedKindFromHash, useTaskIdFromHash } from "./taskNavigation";

interface TasksPageProps {
  taskId?: string | null;
  removed?: RemovedTasksKind | null;
}

function leaveToTasks(): void {
  if (canGoBack()) {
    goBack();
  } else {
    openTasks();
  }
}

function showRemoved(kind: RemovedTasksKind | null): void {
  if (kind) {
    openRemovedTasks(kind);
  } else {
    leaveToTasks();
  }
}

export function TasksPage({ taskId, removed }: TasksPageProps = {}) {
  const hashTaskId = useTaskIdFromHash();
  const hashRemoved = useRemovedKindFromHash();
  const selected = taskId === undefined ? hashTaskId : taskId;
  const removedKind = removed === undefined ? hashRemoved : removed;
  const [startLane, setStartLane] = useState<TaskContract | null>(null);

  if (selected) {
    return (
      <div className="flex min-h-0 flex-1 flex-col">
        <TaskDetail taskId={selected} onBack={leaveToTasks} onStartLane={setStartLane} />
        <StartLaneDialog task={startLane} onClose={() => setStartLane(null)} />
      </div>
    );
  }

  return <TasksWorkspace removed={removedKind} onRemovedChange={showRemoved} />;
}
