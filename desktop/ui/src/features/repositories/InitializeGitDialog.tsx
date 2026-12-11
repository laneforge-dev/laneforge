import { ConfirmDialog } from "../../components/ConfirmDialog";
import { useRetainedValue } from "../../lib/useRetainedValue";
import { useStore } from "../../state/createStore";
import { uiStore } from "../../state/stores";
import { closeInitializeGit, initializeGitAndImport } from "./importSessions";

export function InitializeGitDialog() {
  const openRequest = useStore(uiStore).initializeGit;
  const request = useRetainedValue(openRequest);
  const count = request?.importKeys.length ?? 0;

  return (
    <ConfirmDialog
      open={openRequest !== null}
      title="Initialize Git here?"
      body={`${request?.path ?? ""} is not a Git repository yet. Laneforge only manages work in Git repositories.`}
      detail={
        <p>
          Laneforge runs <code>git init</code>, commits every file in the folder as “Initial commit” with your Git settings, and adds the
          repository.
          {count > 0 && (count === 1 ? " Then it imports the selected session." : ` Then it imports the ${count} selected sessions.`)}
        </p>
      }
      confirmLabel="Initialize Git"
      onCancel={closeInitializeGit}
      onConfirm={() => {
        if (request) {
          void initializeGitAndImport(request.path, request.importKeys);
        }
      }}
    />
  );
}
