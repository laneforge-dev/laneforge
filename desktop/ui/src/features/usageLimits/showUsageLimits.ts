import { toast } from "sonner";
import { usageSummary } from "./usageLimitFormat";
import { loadUsageLimits, snapshotFor, usageLimitsStore } from "./usageLimitsStore";

export async function showUsageLimits(agentId: string): Promise<void> {
  if (!usageLimitsStore.get().loaded) {
    await loadUsageLimits();
  }

  const state = usageLimitsStore.get();
  const snapshot = snapshotFor(state, agentId);
  if (!snapshot && state.error) {
    toast.error(state.error);
    return;
  }

  toast(usageSummary(snapshot, Date.now()));
}
