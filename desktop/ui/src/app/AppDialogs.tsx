import { ImportSessionsDialog } from "../features/repositories/ImportSessionsDialog";
import { InitializeGitDialog } from "../features/repositories/InitializeGitDialog";
import { NewLaneDialog } from "../features/repositories/NewLaneDialog";
import { ScanFolderDialog } from "../features/repositories/ScanFolderDialog";
import { NewTaskDialog } from "../features/tasks/NewTaskDialog";
import { RenameLaneDialog } from "../components/lanes/RenameLaneDialog";
import { ResolveConflictsDialog } from "../components/lanes/ResolveConflictsDialog";
import { closeNewTask, newTaskStore } from "../domain/tasks/newTask";
import { useStore } from "../state/createStore";

function RequestedNewTaskDialog() {
  const request = useStore(newTaskStore);
  return <NewTaskDialog request={request} onClose={closeNewTask} />;
}

export function AppDialogs() {
  return (
    <>
      <NewLaneDialog />
      <RequestedNewTaskDialog />
      <RenameLaneDialog />
      <ResolveConflictsDialog />
      <ImportSessionsDialog />
      <ScanFolderDialog />
      <InitializeGitDialog />
    </>
  );
}
