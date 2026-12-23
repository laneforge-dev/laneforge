import { resolveRequestStore } from "../../domain/laneGit/resolveRequest";
import { useRetainedValue } from "../../lib/useRetainedValue";
import { useStore } from "../../state/createStore";
import { RequestedResolveDialog } from "./RequestedResolveDialog";

export function ResolveConflictsDialog() {
  const request = useStore(resolveRequestStore);
  const shown = useRetainedValue(request);
  return shown && <RequestedResolveDialog request={shown} open={request !== null} />;
}
